using Application.Interfaces;
using Domain.Entities;
using Google.Cloud.Firestore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for user data persistence in Firestore.
/// Handles CRUD operations for patient and doctor entities.
/// Each user's Firestore document ID is their Firebase UID.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly FirestoreDb _firestore;

    public UserRepository(FirestoreDb firestore)
    {
        _firestore = firestore;
    }

    /// <summary>
    /// Check if an email exists in either patients or doctors collections.
    /// </summary>
    public async Task<bool> CheckEmailExistsAsync(string email)
    {
        try
        {
            // Check in patients collection
            var patientSnapshot = await _firestore
                .Collection("patients")
                .WhereEqualTo("email", email.ToLower())
                .Limit(1)
                .GetSnapshotAsync();

            if (patientSnapshot.Count > 0)
                return true;

            // Check in doctors collection
            var doctorSnapshot = await _firestore
                .Collection("doctors")
                .WhereEqualTo("email", email.ToLower())
                .Limit(1)
                .GetSnapshotAsync();

            return doctorSnapshot.Count > 0;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to check email existence: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Create a new patient document in Firestore at /patients/{uid}
    /// </summary>
    public async Task CreatePatientAsync(Patient patient)
    {
        try
        {
            await _firestore
                .Collection("patients")
                .Document(patient.Id)
                .SetAsync(new
                {
                    id = patient.Id,
                    email = patient.Email.ToLower(),
                    name = patient.Name,
                    phone = patient.Phone,
                    bloodType = patient.BloodType,
                    dateOfBirth = patient.DateOfBirth,
                    medicalHistory = patient.MedicalHistory ?? "",
                    createdAt = patient.CreatedAt,
                    updatedAt = patient.UpdatedAt
                });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to create patient: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Create a new doctor document in Firestore at /doctors/{uid}
    /// </summary>
    public async Task CreateDoctorAsync(Doctor doctor)
    {
        try
        {
            await _firestore
                .Collection("doctors")
                .Document(doctor.Id)
                .SetAsync(new
                {
                    id = doctor.Id,
                    email = doctor.Email.ToLower(),
                    name = doctor.Name,
                    phone = doctor.Phone,
                    specialty = doctor.Specialty,
                    clinicAddress = doctor.ClinicAddress,
                    consultationFee = doctor.ConsultationFee,
                    schedule = doctor.Schedule,
                    acceptingAppointments = false,
                    ratingScore = doctor.RatingScore,
                    totalRatings = doctor.TotalRatings,
                    createdAt = doctor.CreatedAt,
                    updatedAt = doctor.UpdatedAt
                });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to create doctor: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Retrieve a patient by Firebase UID
    /// </summary>
    public async Task<Patient?> GetPatientAsync(string uid)
    {
        try
        {
            var snapshot = await _firestore
                .Collection("patients")
                .Document(uid)
                .GetSnapshotAsync();

            if (!snapshot.Exists)
                return null;

            var data = snapshot.ToDictionary();
            return new Patient
            {
                Id = uid,
                Email = data["email"].ToString() ?? "",
                Name = data["name"].ToString() ?? "",
                Phone = data["phone"].ToString() ?? "",
                BloodType = data["bloodType"].ToString() ?? "",
                DateOfBirth = ((Timestamp)data["dateOfBirth"]).ToDateTime(),
                MedicalHistory = data.ContainsKey("medicalHistory") ? data["medicalHistory"].ToString() : null,
                CreatedAt = ((Timestamp)data["createdAt"]).ToDateTime(),
                UpdatedAt = ((Timestamp)data["updatedAt"]).ToDateTime()
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get patient: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Retrieve a doctor by Firebase UID
    /// </summary>
    public async Task<Doctor?> GetDoctorAsync(string uid)
    {
        try
        {
            var snapshot = await _firestore
                .Collection("doctors")
                .Document(uid)
                .GetSnapshotAsync();

            if (!snapshot.Exists)
                return null;

            var data = snapshot.ToDictionary();
            var schedule = ConvertMapToScheduleData(data["schedule"]);

            return new Doctor
            {
                Id = uid,
                Email = data["email"].ToString() ?? "",
                Name = data["name"].ToString() ?? "",
                Phone = data["phone"].ToString() ?? "",
                Specialty = data["specialty"].ToString() ?? "",
                ClinicAddress = data["clinicAddress"].ToString() ?? "",
                ConsultationFee = decimal.Parse(data["consultationFee"].ToString() ?? "0"),
                Schedule = schedule,
                RatingScore = decimal.Parse((data.ContainsKey("ratingScore") ? data["ratingScore"] : 0).ToString() ?? "0"),
                TotalRatings = int.Parse((data.ContainsKey("totalRatings") ? data["totalRatings"] : 0).ToString() ?? "0"),
                AcceptingAppointments = data.ContainsKey("acceptingAppointments") ? bool.Parse(data["acceptingAppointments"].ToString() ?? "false") : false,
                CreatedAt = ((Timestamp)data["createdAt"]).ToDateTime(),
                UpdatedAt = ((Timestamp)data["updatedAt"]).ToDateTime()
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get doctor: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Determine user's role by checking if they exist as patient or doctor
    /// </summary>
    public async Task<(bool IsPatient, bool IsDoctor)> GetUserRoleAsync(string uid)
    {
        try
        {
            var patientSnapshot = await _firestore
                .Collection("patients")
                .Document(uid)
                .GetSnapshotAsync();

            var doctorSnapshot = await _firestore
                .Collection("doctors")
                .Document(uid)
                .GetSnapshotAsync();

            return (patientSnapshot.Exists, doctorSnapshot.Exists);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get user role: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update an existing patient document in Firestore
    /// </summary>
    public async Task UpdatePatientAsync(Patient patient)
    {
        try
        {
            var updates = new Dictionary<string, object>
            {
                { "name", patient.Name },
                { "phone", patient.Phone },
                { "bloodType", patient.BloodType },
                { "dateOfBirth", patient.DateOfBirth },
                { "medicalHistory", patient.MedicalHistory ?? "" },
                { "updatedAt", patient.UpdatedAt }
            };

            await _firestore
                .Collection("patients")
                .Document(patient.Id)
                .UpdateAsync(updates);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to update patient: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update an existing doctor document in Firestore
    /// </summary>
    public async Task UpdateDoctorAsync(Doctor doctor)
    {
        try
        {
            var updates = new Dictionary<string, object>
            {
                { "name", doctor.Name },
                { "phone", doctor.Phone },
                { "clinicAddress", doctor.ClinicAddress },
                { "consultationFee", doctor.ConsultationFee },
                { "schedule", doctor.Schedule },
                { "acceptingAppointments", doctor.AcceptingAppointments },
                { "ratingScore", doctor.RatingScore },
                { "totalRatings", doctor.TotalRatings },
                { "updatedAt", doctor.UpdatedAt }
            };

            await _firestore
                .Collection("doctors")
                .Document(doctor.Id)
                .UpdateAsync(updates);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to update doctor: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Search for doctors by specialty and appointment acceptance status
    /// </summary>
    public async Task<List<Doctor>> SearchDoctorsAsync(string? specialty = null, bool? acceptingAppointments = null)
    {
        try
        {
            Query query = _firestore.Collection("doctors");

            // Add specialty filter if provided
            if (!string.IsNullOrWhiteSpace(specialty))
            {
                query = query.WhereEqualTo("specialty", specialty);
            }

            // Add acceptingAppointments filter if provided
            if (acceptingAppointments.HasValue)
            {
                query = query.WhereEqualTo("acceptingAppointments", acceptingAppointments.Value);
            }

            var snapshot = await query.GetSnapshotAsync();

            var doctors = new List<Doctor>();

            foreach (var docSnapshot in snapshot.Documents)
            {
                var data = docSnapshot.ToDictionary();
                var doctor = new Doctor
                {
                    Id = docSnapshot.Id,
                    Email = data["email"].ToString() ?? "",
                    Name = data["name"].ToString() ?? "",
                    Phone = data["phone"].ToString() ?? "",
                    Specialty = data["specialty"].ToString() ?? "",
                    ClinicAddress = data["clinicAddress"].ToString() ?? "",
                    ConsultationFee = decimal.Parse(data["consultationFee"].ToString() ?? "0"),
                    Schedule = ConvertMapToScheduleData(data["schedule"]),
                    RatingScore = decimal.Parse((data.ContainsKey("ratingScore") ? data["ratingScore"] : 0).ToString() ?? "0"),
                    TotalRatings = int.Parse((data.ContainsKey("totalRatings") ? data["totalRatings"] : 0).ToString() ?? "0"),
                    AcceptingAppointments = data.ContainsKey("acceptingAppointments") ? bool.Parse(data["acceptingAppointments"].ToString() ?? "false") : false,
                    CreatedAt = ((Timestamp)data["createdAt"]).ToDateTime(),
                    UpdatedAt = ((Timestamp)data["updatedAt"]).ToDateTime()
                };

                doctors.Add(doctor);
            }

            return doctors;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to search doctors: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Convert Firestore nested map to ScheduleData object
    /// </summary>
    private static ScheduleData ConvertMapToScheduleData(object scheduleObj)
    {
        var schedule = new ScheduleData();

        if (scheduleObj is IDictionary<string, object> scheduleDict)
        {
            foreach (var day in ScheduleData.DayNames)
            {
                if (scheduleDict.TryGetValue(day, out var dayObj) && dayObj is IDictionary<string, object> dayDict)
                {
                    var dayInfo = new ScheduleDayInfo
                    {
                        Open = dayDict.ContainsKey("open") && (bool)dayDict["open"],
                        StartTime = dayDict.ContainsKey("startTime") ? dayDict["startTime"].ToString() ?? "" : "",
                        EndTime = dayDict.ContainsKey("endTime") ? dayDict["endTime"].ToString() ?? "" : "",
                        Capacity = dayDict.ContainsKey("capacity") && int.TryParse(dayDict["capacity"].ToString(), out var cap) ? cap : 0
                    };
                    schedule[day] = dayInfo;
                }
            }
        }

        return schedule;
    }
}

