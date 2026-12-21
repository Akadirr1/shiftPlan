using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface IRequestDecisionFacade
{
    Task<RequestPreviewDto> PreviewAsync(int id, CancellationToken cancellationToken = default);
    Task<RequestDecisionDto> ApproveAsync(int id, DecideRequest decision, CancellationToken cancellationToken = default);
    Task<RequestDecisionDto> RejectAsync(int id, DecideRequest decision, CancellationToken cancellationToken = default);
}
