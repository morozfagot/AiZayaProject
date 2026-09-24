using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Messages.Events;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Shared.Domain.Results;
using AiZaya.Shared.Feature.Data;
using AiZaya.Shared.Feature.Endpoints;
using AiZaya.Shared.Feature.Messaging;
using AiZaya.Shared.Feature.Results;
using AiZaya.Shared.Feature.Validators;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.ComponentModel;
using System.Text.Json;

namespace AiZaya.Modules.SessionHistory.Feature.Messages;

internal static class Create
{
    public sealed record Command(
        [property: Description("Id сообщения")]
        string MessageId,
        [property: Description("Id сессии")]
        string SessionId,
        [property: Description("Источник сообщения")]
        string Source,
        [property: Description("Роль сообщения (0-UserMessage, 1-AssistantMessage, 2-AssistantResponse)")]
        int Role,
        [property: Description("Вид сообщения (0-Text, 1-ToolUse, 2-ToolResult)")]
        int Kind,
        [property: Description("Текст сообщения")]
        string Content,
        [property: Description("Временная метка")]
        DateTime Timestamp,
        [property: Description("Режим сообщения")]
        string? Mode,
        [property: Description("ToolCalls в JSON")]
        string? ToolCalls,
        [property: Description("Id родительского сообщения")]
        string? ParentMessageId)
        : ICommand<Response>;

    public sealed record Response([property: Description("Id сообщения")] string MessageId);

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.MessageId).Validate(MessageId.Validate);
            RuleFor(x => x.SessionId).Validate(SessionId.Validate);
            RuleFor(x => x.Source).Validate(Source.Validate);
            RuleFor(x => x.Role).Validate(MessageRoleValidator.Validate);
            RuleFor(x => x.Kind).Validate(MessageKindValidator.Validate);
            RuleFor(x => x.Content).Validate(Content.Validate);
            RuleFor(x => x.Timestamp).Validate(Timestamp.Validate);
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder endpoint)
        {
            endpoint.Post<Response>(
                "/messages",
                "Создать сообщение",
                "Создаёт сообщение в сессии и запускает чанкинг",
                [Tags.Messages],
                async (Command command, ISender sender) =>
                {
                    var result = await sender.Send(command);
                    return result.Match(
                        response => TypedResults.Created($"/messages/{response.MessageId}", response),
                        ApiResults.Problem);
                });
        }
    }

    internal sealed class Handler(
        IMessageRepository messageRepository,
        IUnitOfWork unitOfWork)
        : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {

            IReadOnlyList<ToolCall>? toolCalls = null;
            if (request.ToolCalls is not null)
            {
                var tcList = new List<ToolCall>();
                var items = JsonSerializer.Deserialize<List<Dictionary<string, string?>>>(request.ToolCalls);
                if (items is not null)
                {
                    foreach (var item in items)
                    {
                        var tc = ToolCall.Create(
                            item.GetValueOrDefault("ToolName") ?? string.Empty,
                            item.GetValueOrDefault("Arguments"));
                        if (!tc) return tc.Error;
                        tcList.Add(tc.Value);
                    }
                }
                toolCalls = tcList;
            }

            var result = Message.Create(
                MessageId.Create(request.MessageId).Value!,
                SessionId.Create(request.SessionId).Value!,
                Source.Create(request.Source).Value!,
                (MessageRole)request.Role,
                (MessageKind)request.Kind,
                Content.Create(request.Content).Value!,
                Timestamp.Create(request.Timestamp).Value!,
                request.Mode is not null ? Mode.Create(request.Mode).Value : null,
                toolCalls,
                request.ParentMessageId is not null
                    ? ParentMessageId.Create(MessageId.Create(request.ParentMessageId).Value!).Value
                    : null);

            if (!result) return result.Error;

            var message = result.Value;
            messageRepository.Add(message);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new Response(message.Id.Value);
        }
    }

    /// <summary>
    /// EventHandler в том же слайсе, где публикуется MessageCreatedDomainEvent.
    /// Делегирует чанкинг через MediatR в Chunks/Create use case.
    /// </summary>
    internal sealed class MessageCreatedEventHandler(
        ISender sender)
        : DomainEventHandler<MessageCreatedDomainEvent>
    {
        public override async Task Handle(MessageCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            var command = new Chunks.Create.Command(
                domainEvent.MessageId,
                domainEvent.SessionId,
                domainEvent.Source,
                domainEvent.Role,
                domainEvent.Kind,
                domainEvent.Content,
                domainEvent.ToolCalls);

            await sender.Send(command, cancellationToken);
        }
    }
}