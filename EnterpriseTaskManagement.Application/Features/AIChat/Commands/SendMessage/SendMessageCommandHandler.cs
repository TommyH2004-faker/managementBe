
// using System.Text.Json;
// using EnterpriseTaskManagement.Application.Abstractions.Authentication;
// using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
// using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
// using EnterpriseTaskManagement.Application.Features.AIChat.Services;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using EnterpriseTaskManagement.Domain.Entities.AI;
// using MediatR;
// using Microsoft.Extensions.Logging;

// namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.SendMessage;

// public sealed class SendMessageCommandHandler
//     : IRequestHandler<SendMessageCommand, Result<SendMessageResponse>>
// {
//     private readonly IAIConversationRepository _conversationRepository;
//     private readonly IGeminiChatService _geminiChatService;
//     private readonly IEmbeddingService _embeddingService;
//     private readonly IVectorSearchRepository _vectorRepository;
//     private readonly IAIDataQueryService _queryService;
//     private readonly IAIQueryPlanGenerator _queryPlanGenerator;
//     private readonly IAIDataScopeResolver _dataScopeResolver;
//     private readonly IAIDynamicQueryService _dynamicQueryService;
//     private readonly AIQueryRouter _queryRouter;
//     private readonly AIContextBuilder _contextBuilder;
//     private readonly AIPromptBuilder _promptBuilder;
//     private readonly ICurrentUser _currentUser;
//     private readonly ILogger<SendMessageCommandHandler> _logger;

//     public SendMessageCommandHandler(
//         IAIConversationRepository conversationRepository,
//         IGeminiChatService geminiChatService,
//         IEmbeddingService embeddingService,
//         IVectorSearchRepository vectorRepository,
//         IAIDataQueryService queryService,
//         IAIQueryPlanGenerator queryPlanGenerator,
//         IAIDataScopeResolver dataScopeResolver,
//         IAIDynamicQueryService dynamicQueryService,
//         AIQueryRouter queryRouter,
//         AIContextBuilder contextBuilder,
//         AIPromptBuilder promptBuilder,
//         ICurrentUser currentUser,
//         ILogger<SendMessageCommandHandler> logger)
//     {
//         _conversationRepository = conversationRepository;
//         _geminiChatService = geminiChatService;
//         _embeddingService = embeddingService;
//         _vectorRepository = vectorRepository;
//         _queryService = queryService;
//         _queryPlanGenerator = queryPlanGenerator;
//         _dataScopeResolver = dataScopeResolver;
//         _dynamicQueryService = dynamicQueryService;
//         _queryRouter = queryRouter;
//         _contextBuilder = contextBuilder;
//         _promptBuilder = promptBuilder;
//         _currentUser = currentUser;
//         _logger = logger;
//     }

//     public async Task<Result<SendMessageResponse>> Handle(
//         SendMessageCommand request,
//         CancellationToken cancellationToken)
//     {
//         // 1. Kiểm tra tài khoản đăng nhập.
//         if (!_currentUser.UserId.HasValue ||
//             _currentUser.UserId.Value == Guid.Empty)
//         {
//             return Result.Failure<SendMessageResponse>(
//                 CommonErrors.Unauthorized);
//         }

//         var currentUserId = _currentUser.UserId.Value;

//         // 2. Kiểm tra quyền sở hữu conversation.
//         var conversation = await _conversationRepository.GetByIdAsync(
//             request.ConversationId,
//             cancellationToken);

//         if (conversation == null)
//         {
//             return Result.Failure<SendMessageResponse>(
//                 CommonErrors.NotFound);
//         }

//         if (conversation.UserId != currentUserId)
//         {
//             return Result.Failure<SendMessageResponse>(
//                 CommonErrors.Forbidden);
//         }

//         // 3. Lưu tin nhắn người dùng.
//         var userMsgResult = AIChatMessage.Create(
//             conversation.Id,
//             role: "user",
//             content: request.Message);

//         if (userMsgResult.IsFailure)
//         {
//             return Result.Failure<SendMessageResponse>(
//                 userMsgResult.Error);
//         }

//         var userMsg = userMsgResult.Value!;

//         await _conversationRepository.AddMessageAsync(
//             userMsg,
//             cancellationToken);

//         await _conversationRepository.SaveChangesAsync(
//             cancellationToken);

//         // 4. Lấy lịch sử hội thoại.
//         var recentHistory = await _conversationRepository.GetMessagesAsync(
//             conversation.Id,
//             limit: 10,
//             cancellationToken);

//         var geminiHistory = recentHistory
//             .Where(m => m.Id != userMsg.Id)
//             .Select(m => new GeminiMessage(m.Role, m.Content))
//             .ToList();

//         string answer;
//         string answerType;
//         List<ChatSourceDto>? responseSources = null;
//         string? toolUsedJson = null;

//         // 5. Gemini phân tích câu hỏi thành Query Plan.
//         var planResult = await _queryPlanGenerator.GenerateAsync(
//             request.Message,
//             geminiHistory,
//             cancellationToken);

//         var plan = planResult.Plan;
//         var route = plan.Route?.Trim().ToLowerInvariant() ?? "clarify";

//         _logger.LogInformation(
//             "AI Query Plan generated. UserId: {UserId}, Route: {Route}, Entity: {Entity}, IsValid: {IsValid}",
//             currentUserId,
//             route,
//             plan.Entity,
//             planResult.IsValid);

//         // 6. Xử lý câu hỏi ngoài phạm vi.
//         if (route == "out_of_scope")
//         {
//             answer =
//                 "Xin lỗi, tôi chỉ có thể hỗ trợ các thông tin liên quan đến công việc, dự án và dữ liệu trong hệ thống EnterpriseTaskManagement.";

//             answerType = route;
//         }
//         // 7. Xử lý câu hỏi chưa rõ.
//         else if (route == "clarify" || !planResult.IsValid)
//         {
//             answer =
//                 "Tôi chưa hiểu rõ câu hỏi của bạn hoặc chưa thể xác định dữ liệu cần truy vấn. Bạn có thể nêu rõ tên dự án, nhân viên hoặc nội dung cụ thể hơn không?";

//             answerType = "clarify";
//         }
//         else
//         {
//             answerType = route;

//             // 8. Lấy Data Scope từ Backend.
//             // Không nhận quyền truy cập từ Frontend hoặc Gemini.
//             var dataScope = await _dataScopeResolver.ResolveAsync(
//                 cancellationToken);

//             if (dataScope.UserId != currentUserId)
//             {
//                 throw new UnauthorizedAccessException(
//                     "Data Scope không khớp với tài khoản hiện tại.");
//             }

//             var toolResults = new List<AIToolResult>();

//             // 9. Dynamic SQL: thực thi Query Plan.
//             if (route is "sql" or "hybrid")
//             {
//                 try
//                 {
//                     var dynamicResult = await _dynamicQueryService.ExecuteAsync(
//                         plan,
//                         dataScope,
//                         cancellationToken);

//                     toolResults.Add(
//                         new AIToolResult(
//                             ToolName: "dynamic_sql",
//                             Success: true,
//                             Data: dynamicResult,
//                             Error: null));

//                     _logger.LogInformation(
//                         "Dynamic SQL completed. Entity: {Entity}, Rows: {Rows}",
//                         dynamicResult.Entity,
//                         dynamicResult.RowCount);
//                 }
//                 catch (Exception ex)
//                 {
//                     _logger.LogError(
//                         ex,
//                         "Dynamic SQL execution failed. UserId: {UserId}, Entity: {Entity}",
//                         currentUserId,
//                         plan.Entity);

//                     toolResults.Add(
//                         new AIToolResult(
//                             ToolName: "dynamic_sql",
//                             Success: false,
//                             Data: null,
//                             Error: "Không thể truy vấn dữ liệu doanh nghiệp."));
//                 }

//                 // 10. Giữ lại Tool Calling cũ.
//                 // Tool Router vẫn cung cấp các công cụ SQL đã đăng ký.
//                 try
//                 {
//                     var queryContext = new AIQueryContext(
//                         currentUserId,
//                         _currentUser.EmployeeId,
//                         _currentUser.DepartmentId,
//                         _currentUser.IsAdmin);

//                     var rawToolRoute = await _geminiChatService.RouteAsync(
//                         request.Message,
//                         geminiHistory,
//                         cancellationToken);

//                     var toolRoute = _queryRouter.ValidateAndNormalize(
//                         rawToolRoute);

//                     if (toolRoute.Route is "sql" or "hybrid")
//                     {
//                         foreach (var call in toolRoute.Calls)
//                         {
//                             cancellationToken.ThrowIfCancellationRequested();

//                             var toolResult = await _queryService.ExecuteToolAsync(
//                                 call.Tool,
//                                 call.Parameters,
//                                 queryContext,
//                                 cancellationToken);

//                             toolResults.Add(toolResult);
//                         }
//                     }

//                     toolUsedJson = JsonSerializer.Serialize(new
//                     {
//                         queryPlan = plan,
//                         toolCalls = toolRoute.Calls
//                     });
//                 }
//                 catch (Exception ex)
//                 {
//                     _logger.LogError(
//                         ex,
//                         "Legacy AI Tool Calling failed. UserId: {UserId}",
//                         currentUserId);
//                 }
//             }
//             else
//             {
//                 toolUsedJson = JsonSerializer.Serialize(plan);
//             }

//             // 11. Vector RAG.
//             var vectorResults = new List<VectorSearchResult>();

//             if (route is "vector" or "hybrid")
//             {
//                 try
//                 {
//                     var queryEmbedding =
//                         await _embeddingService.EmbedQueryAsync(
//                             request.Message,
//                             cancellationToken);

//                     // Admin được truy cập toàn bộ project.
//                     // Người dùng thường chỉ tìm kiếm trong project được phép.
//                     // Empty array phải được repository hiểu là không có project
//                     // được phép truy cập, không được hiểu thành unrestricted.
//                     Guid[]? allowedProjectIds =
//                         dataScope.CanAccessAllProjects
//                             ? null
//                             : dataScope.AllowedProjectIds.ToArray();

//                     vectorResults = await _vectorRepository.SearchAsync(
//                         queryEmbedding,
//                         allowedProjectIds: allowedProjectIds,
//                         topK: 5,
//                         cancellationToken: cancellationToken);
//                 }
//                 catch (Exception ex)
//                 {
//                     _logger.LogError(
//                         ex,
//                         "Vector search failed. UserId: {UserId}",
//                         currentUserId);
//                 }
//             }

//             // 12. Xây dựng context từ Dynamic SQL, Tool Calling và Vector RAG.
//             var (contextText, sources) = _contextBuilder.Build(
//                 toolResults,
//                 vectorResults);

//             responseSources =
//                 request.IncludeSources && sources.Count > 0
//                     ? sources
//                     : null;

//             // 13. Sinh câu trả lời.
//             if (string.IsNullOrWhiteSpace(contextText))
//             {
//                 answer =
//                     "Hiện tại không tìm thấy dữ liệu liên quan trong hệ thống để trả lời câu hỏi của bạn.";
//             }
//             else
//             {
//                 var systemPrompt = _promptBuilder.BuildSystemPrompt(
//                     contextText);

//                 answer = await _geminiChatService.GenerateAnswerAsync(
//                     systemPrompt,
//                     contextText,
//                     geminiHistory,
//                     request.Message,
//                     cancellationToken);
//             }
//         }

//         // 14. Lưu tin nhắn AI.
//         var sourcesJson =
//             responseSources is { Count: > 0 }
//                 ? JsonSerializer.Serialize(responseSources)
//                 : null;

//         var assistantMsgResult = AIChatMessage.Create(
//             conversation.Id,
//             role: "assistant",
//             content: answer,
//             toolUsed: toolUsedJson,
//             sources: sourcesJson);

//         if (assistantMsgResult.IsFailure)
//         {
//             return Result.Failure<SendMessageResponse>(
//                 assistantMsgResult.Error);
//         }

//         var assistantMsg = assistantMsgResult.Value!;

//         await _conversationRepository.AddMessageAsync(
//             assistantMsg,
//             cancellationToken);

//         // 15. Cập nhật conversation.
//         conversation.UpdateLastMessage();

//         await _conversationRepository.SaveChangesAsync(
//             cancellationToken);

//         return Result.Success(
//             new SendMessageResponse(
//                 conversation.Id,
//                 assistantMsg.Id,
//                 answer,
//                 answerType,
//                 responseSources,
//                 assistantMsg.CreatedAt));
//     }
// }
using System.Diagnostics;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Features.AIChat.Services;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.AI;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.SendMessage;

public sealed class SendMessageCommandHandler
    : IRequestHandler<SendMessageCommand, Result<SendMessageResponse>>
{
    private readonly IAIConversationRepository _conversationRepository;
    private readonly IGeminiChatService _geminiChatService;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchRepository _vectorRepository;
    private readonly IAIDataQueryService _queryService;
    private readonly IAIQueryPlanGenerator _queryPlanGenerator;
    private readonly IAIDataScopeResolver _dataScopeResolver;
    private readonly IAIDynamicQueryService _dynamicQueryService;
    private readonly AIQueryRouter _queryRouter;
    private readonly AIContextBuilder _contextBuilder;
    private readonly AIPromptBuilder _promptBuilder;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<SendMessageCommandHandler> _logger;

    public SendMessageCommandHandler(
        IAIConversationRepository conversationRepository,
        IGeminiChatService geminiChatService,
        IEmbeddingService embeddingService,
        IVectorSearchRepository vectorRepository,
        IAIDataQueryService queryService,
        IAIQueryPlanGenerator queryPlanGenerator,
        IAIDataScopeResolver dataScopeResolver,
        IAIDynamicQueryService dynamicQueryService,
        AIQueryRouter queryRouter,
        AIContextBuilder contextBuilder,
        AIPromptBuilder promptBuilder,
        ICurrentUser currentUser,
        ILogger<SendMessageCommandHandler> logger)
    {
        _conversationRepository = conversationRepository;
        _geminiChatService = geminiChatService;
        _embeddingService = embeddingService;
        _vectorRepository = vectorRepository;
        _queryService = queryService;
        _queryPlanGenerator = queryPlanGenerator;
        _dataScopeResolver = dataScopeResolver;
        _dynamicQueryService = dynamicQueryService;
        _queryRouter = queryRouter;
        _contextBuilder = contextBuilder;
        _promptBuilder = promptBuilder;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<SendMessageResponse>> Handle(
        SendMessageCommand request,
        CancellationToken cancellationToken)
    {
        var totalSw = Stopwatch.StartNew();
        var stepSw = Stopwatch.StartNew();

        // Ghi log thời gian từng bước để biết chính xác bước nào chậm.
        void Lap(string step)
        {
            _logger.LogInformation(
                "[AIChat][Perf] {Step} took {Ms}ms (total {Total}ms)",
                step,
                stepSw.ElapsedMilliseconds,
                totalSw.ElapsedMilliseconds);

            stepSw.Restart();
        }

        // 1. Kiểm tra tài khoản đăng nhập.
        if (!_currentUser.UserId.HasValue ||
            _currentUser.UserId.Value == Guid.Empty)
        {
            return Result.Failure<SendMessageResponse>(
                CommonErrors.Unauthorized);
        }

        var currentUserId = _currentUser.UserId.Value;

        // 2. Kiểm tra quyền sở hữu conversation.
        var conversation = await _conversationRepository.GetByIdAsync(
            request.ConversationId,
            cancellationToken);

        if (conversation == null)
        {
            return Result.Failure<SendMessageResponse>(
                CommonErrors.NotFound);
        }

        if (conversation.UserId != currentUserId)
        {
            return Result.Failure<SendMessageResponse>(
                CommonErrors.Forbidden);
        }

        // 3. Lưu tin nhắn người dùng.
        var userMsgResult = AIChatMessage.Create(
            conversation.Id,
            role: "user",
            content: request.Message);

        if (userMsgResult.IsFailure)
        {
            return Result.Failure<SendMessageResponse>(
                userMsgResult.Error);
        }

        var userMsg = userMsgResult.Value!;

        await _conversationRepository.AddMessageAsync(
            userMsg,
            cancellationToken);

        await _conversationRepository.SaveChangesAsync(
            cancellationToken);

        Lap("SaveUserMessage");

        // 4. Lấy lịch sử hội thoại.
        var recentHistory = await _conversationRepository.GetMessagesAsync(
            conversation.Id,
            limit: 10,
            cancellationToken);

        var geminiHistory = recentHistory
            .Where(m => m.Id != userMsg.Id)
            .Select(m => new GeminiMessage(m.Role, m.Content))
            .ToList();

        Lap("LoadHistory");

        string answer;
        string answerType;
        List<ChatSourceDto>? responseSources = null;
        string? toolUsedJson = null;

        // 5. Gemini phân tích câu hỏi thành Query Plan.
        var planResult = await _queryPlanGenerator.GenerateAsync(
            request.Message,
            geminiHistory,
            cancellationToken);

        var plan = planResult.Plan;
        var route = plan.Route?.Trim().ToLowerInvariant() ?? "clarify";

        _logger.LogInformation(
            "AI Query Plan generated. UserId: {UserId}, Route: {Route}, Entity: {Entity}, IsValid: {IsValid}",
            currentUserId,
            route,
            plan.Entity,
            planResult.IsValid);

        Lap("GeneratePlan (Gemini)");

        // 6. Xử lý câu hỏi ngoài phạm vi.
        if (route == "out_of_scope")
        {
            answer =
                "Xin lỗi, tôi chỉ có thể hỗ trợ các thông tin liên quan đến công việc, dự án và dữ liệu trong hệ thống EnterpriseTaskManagement.";

            answerType = route;
        }
        // 7. Xử lý câu hỏi chưa rõ.
        else if (route == "clarify" || !planResult.IsValid)
        {
            answer =
                "Tôi chưa hiểu rõ câu hỏi của bạn hoặc chưa thể xác định dữ liệu cần truy vấn. Bạn có thể nêu rõ tên dự án, nhân viên hoặc nội dung cụ thể hơn không?";

            answerType = "clarify";
        }
        else
        {
            answerType = route;

            // 8. Lấy Data Scope từ Backend.
            // Không nhận quyền truy cập từ Frontend hoặc Gemini.
            var dataScope = await _dataScopeResolver.ResolveAsync(
                cancellationToken);

            if (dataScope.UserId != currentUserId)
            {
                throw new UnauthorizedAccessException(
                    "Data Scope không khớp với tài khoản hiện tại.");
            }

            Lap("ResolveDataScope");

            var needSql = route is "sql" or "hybrid";
            var needVector = route is "vector" or "hybrid";

            var toolResults = new List<AIToolResult>();
            var vectorResults = new List<VectorSearchResult>();

            // 9. Khởi động Dynamic SQL (chưa await).
            // Dynamic SQL dùng DB, còn Embedding là HTTP call tới Gemini,
            // hai việc này độc lập nên chạy song song được và không dùng chung DbContext.
            Task<AIToolResult>? sqlTask = null;

            if (needSql)
            {
                sqlTask = RunDynamicSqlAsync();
            }

            async Task<AIToolResult> RunDynamicSqlAsync()
            {
                try
                {
                    var dynamicResult = await _dynamicQueryService.ExecuteAsync(
                        plan,
                        dataScope,
                        cancellationToken);

                    _logger.LogInformation(
                        "Dynamic SQL completed. Entity: {Entity}, Rows: {Rows}",
                        dynamicResult.Entity,
                        dynamicResult.RowCount);

                    return new AIToolResult(
                        ToolName: "dynamic_sql",
                        Success: true,
                        Data: dynamicResult,
                        Error: null);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Dynamic SQL execution failed. UserId: {UserId}, Entity: {Entity}",
                        currentUserId,
                        plan.Entity);

                    return new AIToolResult(
                        ToolName: "dynamic_sql",
                        Success: false,
                        Data: null,
                        Error: "Không thể truy vấn dữ liệu doanh nghiệp.");
                }
            }

            // 10. Vector RAG: Embedding chạy song song với Dynamic SQL.
            // Search vector (DB) chỉ chạy sau khi Dynamic SQL xong để tránh
            // hai query dùng chung DbContext cùng lúc.
            if (needVector)
            {
                try
                {
                    var embedTask = _embeddingService.EmbedQueryAsync(
                        request.Message,
                        cancellationToken);

                    // Chờ Dynamic SQL xong trước khi đụng tới DB lần nữa.
                    if (sqlTask != null)
                    {
                        await sqlTask;
                    }

                    var queryEmbedding = await embedTask;

                    // Admin được truy cập toàn bộ project.
                    // Người dùng thường chỉ tìm kiếm trong project được phép.
                    // Empty array phải được repository hiểu là không có project
                    // được phép truy cập, không được hiểu thành unrestricted.
                    Guid[]? allowedProjectIds =
                        dataScope.CanAccessAllProjects
                            ? null
                            : dataScope.AllowedProjectIds.ToArray();

                    vectorResults = await _vectorRepository.SearchAsync(
                        queryEmbedding,
                        allowedProjectIds: allowedProjectIds,
                        topK: 5,
                        cancellationToken: cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Vector search failed. UserId: {UserId}",
                        currentUserId);
                }

                Lap("Embedding + VectorSearch");
            }

            // Lấy kết quả Dynamic SQL (nếu chưa await ở trên).
            var dynamicSqlSucceeded = false;

            if (sqlTask != null)
            {
                var sqlResult = await sqlTask;
                toolResults.Add(sqlResult);
                dynamicSqlSucceeded = sqlResult.Success;

                Lap("DynamicSQL (wait)");
            }

            // 11. Legacy Tool Calling: CHỈ chạy khi Dynamic SQL thất bại.
            // Trước đây bước này luôn chạy và tốn thêm 1 lần gọi Gemini (RouteAsync).
            if (needSql && !dynamicSqlSucceeded)
            {
                try
                {
                    var queryContext = new AIQueryContext(
                        currentUserId,
                        _currentUser.EmployeeId,
                        _currentUser.DepartmentId,
                        _currentUser.IsAdmin);

                    var rawToolRoute = await _geminiChatService.RouteAsync(
                        request.Message,
                        geminiHistory,
                        cancellationToken);

                    var toolRoute = _queryRouter.ValidateAndNormalize(
                        rawToolRoute);

                    if (toolRoute.Route is "sql" or "hybrid")
                    {
                        foreach (var call in toolRoute.Calls)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            var toolResult = await _queryService.ExecuteToolAsync(
                                call.Tool,
                                call.Parameters,
                                queryContext,
                                cancellationToken);

                            toolResults.Add(toolResult);
                        }
                    }

                    toolUsedJson = JsonSerializer.Serialize(new
                    {
                        queryPlan = plan,
                        toolCalls = toolRoute.Calls
                    });
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Legacy AI Tool Calling failed. UserId: {UserId}",
                        currentUserId);
                }

                Lap("LegacyToolCalling (fallback, Gemini)");
            }

            toolUsedJson ??= JsonSerializer.Serialize(plan);

            // 12. Xây dựng context từ Dynamic SQL, Tool Calling và Vector RAG.
            var (contextText, sources) = _contextBuilder.Build(
                toolResults,
                vectorResults);

            responseSources =
                request.IncludeSources && sources.Count > 0
                    ? sources
                    : null;

            // 13. Sinh câu trả lời.
            if (string.IsNullOrWhiteSpace(contextText))
            {
                answer =
                    "Hiện tại không tìm thấy dữ liệu liên quan trong hệ thống để trả lời câu hỏi của bạn.";
            }
            else
            {
                var systemPrompt = _promptBuilder.BuildSystemPrompt(
                    contextText);

                answer = await _geminiChatService.GenerateAnswerAsync(
                    systemPrompt,
                    contextText,
                    geminiHistory,
                    request.Message,
                    cancellationToken);

                Lap("GenerateAnswer (Gemini)");
            }
        }

        // 14. Lưu tin nhắn AI.
        var sourcesJson =
            responseSources is { Count: > 0 }
                ? JsonSerializer.Serialize(responseSources)
                : null;

        var assistantMsgResult = AIChatMessage.Create(
            conversation.Id,
            role: "assistant",
            content: answer,
            toolUsed: toolUsedJson,
            sources: sourcesJson);

        if (assistantMsgResult.IsFailure)
        {
            return Result.Failure<SendMessageResponse>(
                assistantMsgResult.Error);
        }

        var assistantMsg = assistantMsgResult.Value!;

        await _conversationRepository.AddMessageAsync(
            assistantMsg,
            cancellationToken);

        // 15. Cập nhật conversation.
        conversation.UpdateLastMessage();

        await _conversationRepository.SaveChangesAsync(
            cancellationToken);

        Lap("SaveAssistantMessage");

        _logger.LogInformation(
            "[AIChat][Perf] TOTAL {Total}ms. Route: {Route}",
            totalSw.ElapsedMilliseconds,
            answerType);

        return Result.Success(
            new SendMessageResponse(
                conversation.Id,
                assistantMsg.Id,
                answer,
                answerType,
                responseSources,
                assistantMsg.CreatedAt));
    }
}