using Application.Interfaces;
using Domain.Entities;
using Google.Cloud.Firestore;

namespace Infrastructure.Repositories;

public class RatingRepository : IRatingRepository
{
    private readonly FirestoreDb _firestore;

    public RatingRepository(FirestoreDb firestore)
    {
        _firestore = firestore;
    }

    public async Task<Rating?> GetRatingByAppointmentIdAsync(string appointmentId)
    {
        var query = _firestore.Collection("ratings")
            .WhereEqualTo("AppointmentId", appointmentId)
            .Limit(1);

        var snapshot = await query.GetSnapshotAsync();
        if (!snapshot.Documents.Any()) return null;

        var doc = snapshot.Documents[0];
        return doc.ConvertTo<Rating>();
    }

    public async Task<List<Rating>> GetDoctorRatingsAsync(string doctorId)
    {
        var query = _firestore.Collection("ratings")
            .WhereEqualTo("DoctorId", doctorId)
            .OrderByDescending("CreatedAt");

        var snapshot = await query.GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<Rating>()).ToList();
    }

    public async Task CreateRatingAsync(Rating rating)
    {
        var docRef = _firestore.Collection("ratings").Document(rating.Id);
        await docRef.SetAsync(rating);
    }

    public async Task UpdateRatingAsync(Rating rating)
    {
        var docRef = _firestore.Collection("ratings").Document(rating.Id);
        await docRef.SetAsync(rating, SetOptions.MergeAll);
    }
}
