using Domain.Entities;

namespace Application.Interfaces;

public interface IRatingRepository
{
    Task<Rating?> GetRatingByAppointmentIdAsync(string appointmentId);
    Task<List<Rating>> GetDoctorRatingsAsync(string doctorId);
    Task CreateRatingAsync(Rating rating);
    Task UpdateRatingAsync(Rating rating);
}
