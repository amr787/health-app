namespace Domain.Enums;

/// <summary>
/// Appointment lifecycle status.
/// PENDING: Appointment is booked and awaiting completion
/// COMPLETED: Doctor marked appointment as completed
/// NO_SHOW: Patient did not show up for appointment
/// CANCELLED: Either doctor or patient cancelled the appointment
/// </summary>
public enum AppointmentStatus
{
    PENDING = 1,
    COMPLETED = 2,
    NO_SHOW = 3,
    CANCELLED = 4
}
