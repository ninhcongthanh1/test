using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký kênh kết nối HTTP/2 và Client Stub dạng Singleton
var gradingServiceUrl = builder.Configuration["GradingServiceUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingServiceUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.Api",
    restEndpoint = "POST /api/submissions",
    internalGrpcTarget = gradingServiceUrl
}));

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient) =>
{
    var submission = new StoredSubmission(
        SubmissionId: 1001,
        request.AssignmentId,
        request.StudentId,
        request.AnswerText);

    try
    {
        var gradingReply = await gradingClient.GradeSubmissionAsync(new GradeSubmissionRequest
        {
            SubmissionId = submission.SubmissionId,
            AssignmentId = submission.AssignmentId,
            StudentId = submission.StudentId,
            AnswerText = submission.AnswerText
        });

        return Results.Ok(new SubmissionResult(
            submission.SubmissionId,
            gradingReply.Score,
            gradingReply.Feedback,
            gradingReply.Grader));
    }
    catch (RpcException ex)
    {
        return Results.Problem(
            title: "Khong the ket noi toi dich vu cham bai noi bo (Grading.GrpcService)",
            detail: $"Ma trang thai gRPC: {ex.StatusCode} - {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

public sealed record SubmitAssignmentRequest(
    int AssignmentId,
    string StudentId,
    string AnswerText);

public sealed record StoredSubmission(
    int SubmissionId,
    int AssignmentId,
    string StudentId,
    string AnswerText);

public sealed record SubmissionResult(
    int SubmissionId,
    int Score,
    string Feedback,
    string Grader);