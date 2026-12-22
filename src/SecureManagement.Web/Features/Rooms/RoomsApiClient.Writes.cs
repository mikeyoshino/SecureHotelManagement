using SecureManagement.Contracts.Rooms;

namespace SecureManagement.Web.Features.Rooms;

public sealed partial class RoomsApiClient
{
    private Task<T> PostAsync<T>(string route, object request, CancellationToken ct) =>
        SendAsync<T>(new(HttpMethod.Post, route) { Content = JsonContent.Create(request, request.GetType()) },ct);

    public Task<MutationResult> SubmitAsync(IRoomWrite request, CancellationToken ct = default) => request switch
    {
        SaveBuildingRequest x => SaveBuildingAsync(x,ct),
        SaveFloorRequest x => SaveFloorAsync(x,ct),
        SaveAmenityRequest x => SaveAmenityAsync(x,ct),
        SaveRoomTypeRequest x => SaveRoomTypeAsync(x,ct),
        RemoveSetupItemRequest x => RemoveSetupItemAsync(x,ct),
        SaveRoomRequest x => SaveRoomAsync(x,ct),
        RetireRoomRequest x => RetireRoomAsync(x,ct),
        SavePolicyRequest x => SavePolicyAsync(x,ct),
        SendToCleaningRequest x => SendToCleaningAsync(x,ct),
        AssignWorkerRequest x => AssignWorkerAsync(x,ct),
        StartCleaningRequest x => StartCleaningAsync(x,ct),
        FinishCleaningRequest x => FinishCleaningAsync(x,ct),
        InspectRoomRequest x => InspectRoomAsync(x,ct),
        ReportRepairRequest x => ReportRepairAsync(x,ct),
        CompleteRepairRequest x => CompleteRepairAsync(x,ct),
        CloseRoomRequest x => CloseRoomAsync(x,ct),
        ReturnRoomRequest x => ReturnRoomAsync(x,ct),
        HoldRoomsRequest x => HoldRoomsAsync(x,ct),
        ConfirmRoomsRequest x => ConfirmRoomsAsync(x,ct),
        ReleaseHoldRequest x => ReleaseHoldAsync(x,ct),
        EditReservationRequest x => EditReservationAsync(x,ct),
        ReassignRoomRequest x => ReassignRoomAsync(x,ct),
        RequestCancellationRequest x => RequestCancellationAsync(x,ct),
        DecideCancellationRequest x => DecideCancellationAsync(x,ct),
        QueueArrivalRequest x => QueueArrivalAsync(x,ct),
        CheckInRequest x => CheckInAsync(x,ct),
        SetDndRequest x => SetDndAsync(x,ct),
        ChangeDepartureRequest x => ChangeDepartureAsync(x,ct),
        MoveGuestRequest x => MoveGuestAsync(x,ct),
        CheckOutRequest x => CheckOutAsync(x,ct),
        _ => throw new ArgumentException("Unknown operation")
    };
    public Task<MutationResult> SaveBuildingAsync(SaveBuildingRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SaveBuildingRequest.Route, request, ct);

    public Task<MutationResult> SaveFloorAsync(SaveFloorRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SaveFloorRequest.Route, request, ct);

    public Task<MutationResult> SaveAmenityAsync(SaveAmenityRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SaveAmenityRequest.Route, request, ct);

    public Task<MutationResult> SaveRoomTypeAsync(SaveRoomTypeRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SaveRoomTypeRequest.Route, request, ct);

    public Task<MutationResult> RemoveSetupItemAsync(RemoveSetupItemRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(RemoveSetupItemRequest.Route, request, ct);

    public Task<MutationResult> SaveRoomAsync(SaveRoomRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SaveRoomRequest.Route, request, ct);

    public Task<MutationResult> RetireRoomAsync(RetireRoomRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(RetireRoomRequest.Route, request, ct);

    public Task<MutationResult> SavePolicyAsync(SavePolicyRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SavePolicyRequest.Route, request, ct);

    public Task<MutationResult> SendToCleaningAsync(SendToCleaningRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SendToCleaningRequest.Route, request, ct);

    public Task<MutationResult> AssignWorkerAsync(AssignWorkerRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(AssignWorkerRequest.Route, request, ct);

    public Task<MutationResult> StartCleaningAsync(StartCleaningRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(StartCleaningRequest.Route, request, ct);

    public Task<MutationResult> FinishCleaningAsync(FinishCleaningRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(FinishCleaningRequest.Route, request, ct);

    public Task<MutationResult> InspectRoomAsync(InspectRoomRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(InspectRoomRequest.Route, request, ct);

    public Task<MutationResult> ReportRepairAsync(ReportRepairRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(ReportRepairRequest.Route, request, ct);

    public Task<MutationResult> CompleteRepairAsync(CompleteRepairRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(CompleteRepairRequest.Route, request, ct);

    public Task<MutationResult> CloseRoomAsync(CloseRoomRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(CloseRoomRequest.Route, request, ct);

    public Task<MutationResult> ReturnRoomAsync(ReturnRoomRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(ReturnRoomRequest.Route, request, ct);

    public Task<MutationResult> HoldRoomsAsync(HoldRoomsRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(HoldRoomsRequest.Route, request, ct);

    public Task<MutationResult> ConfirmRoomsAsync(ConfirmRoomsRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(ConfirmRoomsRequest.Route, request, ct);

    public Task<MutationResult> ReleaseHoldAsync(ReleaseHoldRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(ReleaseHoldRequest.Route, request, ct);

    public Task<MutationResult> EditReservationAsync(EditReservationRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(EditReservationRequest.Route, request, ct);

    public Task<MutationResult> ReassignRoomAsync(ReassignRoomRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(ReassignRoomRequest.Route, request, ct);

    public Task<MutationResult> RequestCancellationAsync(RequestCancellationRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(RequestCancellationRequest.Route, request, ct);

    public Task<MutationResult> DecideCancellationAsync(DecideCancellationRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(DecideCancellationRequest.Route, request, ct);

    public Task<MutationResult> QueueArrivalAsync(QueueArrivalRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(QueueArrivalRequest.Route, request, ct);

    public Task<MutationResult> CheckInAsync(CheckInRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(CheckInRequest.Route, request, ct);

    public Task<MutationResult> SetDndAsync(SetDndRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(SetDndRequest.Route, request, ct);

    public Task<MutationResult> ChangeDepartureAsync(ChangeDepartureRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(ChangeDepartureRequest.Route, request, ct);

    public Task<MutationResult> MoveGuestAsync(MoveGuestRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(MoveGuestRequest.Route, request, ct);

    public Task<MutationResult> CheckOutAsync(CheckOutRequest request, CancellationToken ct = default) =>
        PostAsync<MutationResult>(CheckOutRequest.Route, request, ct);
}
