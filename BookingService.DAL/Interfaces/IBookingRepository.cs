using BookingService.Models;
using BookingService.Models.ViewModels;

public interface IBookingRepository
{

    // ================= BOOKINGS =================
    List<UserBookingViewModel> GetUserBookings(int userId);

    int CreateBooking(int userId, BookServiceViewModel model);

    BookingDetailsViewModel? GetBookingDetails(int bookingId, int userId);

    bool CancelBooking(int bookingId, int userId);

    // ================= PAYMENTS =================
    List<UserPaymentViewModel> GetUserPayments(int userId);

    PayNowViewModel? GetPaymentDetails(int bookingId);

    bool CompletePayment(int bookingId, string method);

    // ================= REVIEWS =================
    ReviewViewModel? GetReviewBooking(int bookingId, int userId);

    bool AddReview(ReviewViewModel model);

    bool HasReview(int bookingId, int userId);

    List<ReviewViewModel> GetUserReviews(int userId);

    // ================= OTP (ONLY BOOKING OTP) =================
    string CreateBookingOtp(int userId);

    bool VerifyBookingOtp(int userId, string otp);

    void ResendBookingOtp(int userId);

    Otpverification? GetLatestBookingOtp(int userId);

    // ================= LIFECYCLE =================
    void SendToProviders(int bookingId);

    void ProviderAccepted(int bookingId, int providerId);

    void StartInProgress(int bookingId);

    void ProviderNearUser(int bookingId);

    void MarkServiceCompleted(int bookingId, int v);

    // ================= USER CONFIRMATION (NEW FLOW) =================
    void ConfirmServiceByUser(int bookingId, int userId, bool isConfirmed);


    ProviderBookingDetailsViewModel? GetProviderBookingDetails(int bookingId);
}