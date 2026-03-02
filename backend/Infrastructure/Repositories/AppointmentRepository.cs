using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Google.Cloud.Firestore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for appointment data persistence in Firestore.
/// Handles CRUD operations and queries for appointment entities.
/// Appointments stored at /appointments/{appointmentId}
/// </summary>
public class AppointmentRepository : IAppointmentRepository
{
    private readonly FirestoreDb _firestore;

    public AppointmentRepository(FirestoreDb firestore)
    {
        _firestore = firestore;
    }

    /// <summary>
    /// Create a new appointment document in Firestore
    /// </summary>
    public async Task CreateAppointmentAsync(Appointment appointment)
    {
        try
        {
            await _firestore
                .Collection("appointments")
                .Document(appointment.Id)
                .SetAsync(new
                {
                    id = appointment.Id,
                    doctorId = appointment.DoctorId,
                    patientId = appointment.PatientId,
                    appointmentDateTime = appointment.AppointmentDateTime,
                    queueNumber = appointment.QueueNumber,
                    status = appointment.Status.ToString(),
                    consultationFee = appointment.ConsultationFee,
                    createdAt = appointment.CreatedAt,
                    updatedAt = appointment.UpdatedAt,
                    // snapshot fields
                    patientDataSnapshot = appointment.PatientData,
                    doctorName = appointment.DoctorName,
                    doctorSpecialty = appointment.DoctorSpecialty,
                    doctorAddress = appointment.DoctorAddress,
                    feeSnapshot = appointment.FeeSnapshot,
                    cancellationReason = appointment.CancellationReason,
                    cancelledBy = appointment.CancelledBy,
                    lastActionLog = appointment.LastActionLog
                });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to create appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Retrieve an appointment by ID
    /// </summary>
    public async Task<Appointment?> GetAppointmentAsync(string appointmentId)
    {
        try
        {
            var snapshot = await _firestore
                .Collection("appointments")
                .Document(appointmentId)
                .GetSnapshotAsync();

            if (!snapshot.Exists)
                return null;

            var data = snapshot.ToDictionary();
            var appointment = new Appointment
            {
                Id = appointmentId,
                DoctorId = data["doctorId"].ToString() ?? "",
                PatientId = data["patientId"].ToString() ?? "",
                AppointmentDateTime = ((Timestamp)data["appointmentDateTime"]).ToDateTime(),
                QueueNumber = int.Parse(data["queueNumber"].ToString() ?? "0"),
                Status = Enum.Parse<AppointmentStatus>(data["status"].ToString() ?? "PENDING"),
                ConsultationFee = decimal.Parse(data["consultationFee"].ToString() ?? "0"),
                CreatedAt = ((Timestamp)data["createdAt"]).ToDateTime(),
                UpdatedAt = ((Timestamp)data["updatedAt"]).ToDateTime()
            };

            // optional snapshot and audit props
            if (data.ContainsKey("patientDataSnapshot") && data["patientDataSnapshot"] is IDictionary<string, object> patData)
            {
                appointment.PatientData = new PatientDataSnapshot
                {
                    Id = patData.ContainsKey("id") ? patData["id"].ToString() ?? "" : "",
                    Name = patData.ContainsKey("name") ? patData["name"].ToString() ?? "" : "",
                    Phone = patData.ContainsKey("phone") ? patData["phone"].ToString() ?? "" : "",
                    BloodType = patData.ContainsKey("bloodType") ? patData["bloodType"].ToString() ?? "" : "",
                    DateOfBirth = patData.ContainsKey("dateOfBirth") ? ((Timestamp)patData["dateOfBirth"]).ToDateTime() : default
                };
            }
            if (data.ContainsKey("doctorName"))
                appointment.DoctorName = data["doctorName"].ToString();
            if (data.ContainsKey("doctorSpecialty"))
                appointment.DoctorSpecialty = data["doctorSpecialty"].ToString();
            if (data.ContainsKey("doctorAddress"))
                appointment.DoctorAddress = data["doctorAddress"].ToString();
            if (data.ContainsKey("feeSnapshot") && decimal.TryParse(data["feeSnapshot"].ToString(), out var fee))
                appointment.FeeSnapshot = fee;
            if (data.ContainsKey("cancellationReason"))
                appointment.CancellationReason = data["cancellationReason"].ToString();
            if (data.ContainsKey("cancelledBy"))
                appointment.CancelledBy = data["cancelledBy"].ToString();
            if (data.ContainsKey("lastActionLog") && data["lastActionLog"] is IList<object> logList)
            {
                appointment.LastActionLog = new List<AppointmentAction>();
                foreach (var item in logList)
                {
                    if (item is IDictionary<string, object> entry)
                    {
                        var action = new AppointmentAction();
                        if (entry.ContainsKey("timestamp"))
                            action.Timestamp = ((Timestamp)entry["timestamp"]).ToDateTime();
                        if (entry.ContainsKey("action"))
                            action.Action = entry["action"].ToString() ?? "";
                        if (entry.ContainsKey("performedBy"))
                            action.PerformedBy = entry["performedBy"].ToString() ?? "";
                        appointment.LastActionLog.Add(action);
                    }
                }
            }

            return appointment;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get all appointments for a doctor on a specific date (by calendar date, not time)
    /// </summary>
    public async Task<List<Appointment>> GetDoctorAppointmentsByDateAsync(string doctorId, DateTime appointmentDate)
    {
        try
        {
            var dateStart = appointmentDate.Date;
            var dateEnd = appointmentDate.Date.AddDays(1);

            var query = _firestore
                .Collection("appointments")
                .WhereEqualTo("doctorId", doctorId)
                .WhereGreaterThanOrEqualTo("appointmentDateTime", dateStart)
                .WhereLessThan("appointmentDateTime", dateEnd);

            var snapshot = await query.GetSnapshotAsync();

            var appointments = new List<Appointment>();
            foreach (var doc in snapshot.Documents)
            {
                appointments.Add(MapToAppointment(doc.Id, doc.ToDictionary()));
            }

            return appointments.OrderBy(a => a.AppointmentDateTime).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get doctor appointments for date: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get all upcoming appointments for a doctor from a given date onwards
    /// </summary>
    public async Task<List<Appointment>> GetDoctorUpcomingAppointmentsAsync(string doctorId, DateTime fromDate)
    {
        try
        {
            var query = _firestore
                .Collection("appointments")
                .WhereEqualTo("doctorId", doctorId)
                .WhereGreaterThanOrEqualTo("appointmentDateTime", fromDate);

            var snapshot = await query.GetSnapshotAsync();

            var appointments = new List<Appointment>();
            foreach (var doc in snapshot.Documents)
            {
                appointments.Add(MapToAppointment(doc.Id, doc.ToDictionary()));
            }

            return appointments.OrderBy(a => a.AppointmentDateTime).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get doctor upcoming appointments: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get all appointments for a patient (upcoming and past)
    /// </summary>
    public async Task<List<Appointment>> GetPatientAppointmentsAsync(string patientId)
    {
        try
        {
            var query = _firestore
                .Collection("appointments")
                .WhereEqualTo("patientId", patientId);

            var snapshot = await query.GetSnapshotAsync();

            var appointments = new List<Appointment>();
            foreach (var doc in snapshot.Documents)
            {
                appointments.Add(MapToAppointment(doc.Id, doc.ToDictionary()));
            }

            return appointments.OrderByDescending(a => a.AppointmentDateTime).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get patient appointments: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Helper that maps Firestore document data to an Appointment entity,
    /// including newly added snapshot and audit fields.
    /// </summary>
    private Appointment MapToAppointment(string id, IDictionary<string, object> data)
    {
        var appointment = new Appointment
        {
            Id = id,
            DoctorId = data["doctorId"].ToString() ?? "",
            PatientId = data["patientId"].ToString() ?? "",
            AppointmentDateTime = ((Timestamp)data["appointmentDateTime"]).ToDateTime(),
            QueueNumber = int.Parse(data["queueNumber"].ToString() ?? "0"),
            Status = Enum.Parse<AppointmentStatus>(data["status"].ToString() ?? "PENDING"),
            ConsultationFee = decimal.Parse(data["consultationFee"].ToString() ?? "0"),
            CreatedAt = ((Timestamp)data["createdAt"]).ToDateTime(),
            UpdatedAt = ((Timestamp)data["updatedAt"]).ToDateTime()
        };

        if (data.ContainsKey("patientDataSnapshot") && data["patientDataSnapshot"] is IDictionary<string, object> patData)
        {
            appointment.PatientData = new PatientDataSnapshot
            {
                Id = patData.ContainsKey("id") ? patData["id"].ToString() ?? "" : "",
                Name = patData.ContainsKey("name") ? patData["name"].ToString() ?? "" : "",
                Phone = patData.ContainsKey("phone") ? patData["phone"].ToString() ?? "" : "",
                BloodType = patData.ContainsKey("bloodType") ? patData["bloodType"].ToString() ?? "" : "",
                DateOfBirth = patData.ContainsKey("dateOfBirth") ? ((Timestamp)patData["dateOfBirth"]).ToDateTime() : default
            };
        }
        if (data.ContainsKey("doctorName"))
            appointment.DoctorName = data["doctorName"].ToString();
        if (data.ContainsKey("doctorSpecialty"))
            appointment.DoctorSpecialty = data["doctorSpecialty"].ToString();
        if (data.ContainsKey("doctorAddress"))
            appointment.DoctorAddress = data["doctorAddress"].ToString();
        if (data.ContainsKey("feeSnapshot") && decimal.TryParse(data["feeSnapshot"].ToString(), out var fee))
            appointment.FeeSnapshot = fee;
        if (data.ContainsKey("cancellationReason"))
            appointment.CancellationReason = data["cancellationReason"].ToString();
        if (data.ContainsKey("cancelledBy"))
            appointment.CancelledBy = data["cancelledBy"].ToString();
        if (data.ContainsKey("lastActionLog") && data["lastActionLog"] is IList<object> logList)
        {
            appointment.LastActionLog = new List<AppointmentAction>();
            foreach (var item in logList)
            {
                if (item is IDictionary<string, object> entry)
                {
                    var action = new AppointmentAction();
                    if (entry.ContainsKey("timestamp"))
                        action.Timestamp = ((Timestamp)entry["timestamp"]).ToDateTime();
                    if (entry.ContainsKey("action"))
                        action.Action = entry["action"].ToString() ?? "";
                    if (entry.ContainsKey("performedBy"))
                        action.PerformedBy = entry["performedBy"].ToString() ?? "";
                    appointment.LastActionLog.Add(action);
                }
            }
        }

        return appointment;
    }

    /// <summary>
    /// Update an appointment (status changes, etc.)
    /// </summary>
    public async Task UpdateAppointmentAsync(Appointment appointment)
    {
        try
        {
            var updates = new Dictionary<string, object>
            {
                { "status", appointment.Status.ToString() },
                { "queueNumber", appointment.QueueNumber },
                { "cancellationReason", appointment.CancellationReason ?? "" },
                { "cancelledBy", appointment.CancelledBy ?? "" },
                { "lastActionLog", appointment.LastActionLog },
                { "updatedAt", appointment.UpdatedAt }
            };

            await _firestore
                .Collection("appointments")
                .Document(appointment.Id)
                .UpdateAsync(updates);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to update appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Delete/cancel an appointment
    /// </summary>
    public async Task DeleteAppointmentAsync(string appointmentId)
    {
        try
        {
            await _firestore
                .Collection("appointments")
                .Document(appointmentId)
                .DeleteAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to delete appointment: {ex.Message}", ex);
        }
    }
}
