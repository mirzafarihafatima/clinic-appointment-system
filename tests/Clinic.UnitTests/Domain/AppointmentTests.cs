using Clinic.Domain.Common;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Clinic.UnitTests.Fakes;

namespace Clinic.UnitTests.Domain;

public class AppointmentTests
{
    private static readonly DateTime Now = TestData.Now;

    [Fact]
    public void Book_valid_slot_creates_scheduled_appointment_with_end_time_from_slot_length()
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(9, 20), "Check-up", Now);

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal(TestData.TomorrowAt(9, 40), appointment.End);
        Assert.Equal("Check-up", appointment.Reason);
    }

    [Fact]
    public void Book_in_the_past_is_rejected()
    {
        var yesterday = Now.Date.AddDays(-1).AddHours(10);

        var ex = Assert.Throws<DomainException>(() =>
            Appointment.Book(TestData.Patient(), TestData.Doctor(), yesterday, "Check-up", Now));

        Assert.Contains("future", ex.Message);
    }

    [Theory]
    [InlineData(8, 40)]   // before the doctor starts
    [InlineData(12, 50)]  // would finish after 13:00
    [InlineData(13, 0)]   // at closing time
    public void Book_outside_working_hours_is_rejected(int hour, int minute)
    {
        Assert.Throws<DomainException>(() =>
            Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(hour, minute), "Check-up", Now));
    }

    [Fact]
    public void Book_off_the_slot_grid_is_rejected()
    {
        // Slots are 09:00, 09:20, 09:40... so 09:10 is not a valid start.
        Assert.Throws<DomainException>(() =>
            Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(9, 10), "Check-up", Now));
    }

    [Fact]
    public void Book_on_weekly_off_day_is_rejected()
    {
        var sunday = new DateTime(2026, 6, 7, 10, 0, 0);

        var ex = Assert.Throws<DomainException>(() =>
            Appointment.Book(TestData.Patient(), TestData.Doctor(), sunday, "Check-up", Now));

        Assert.Contains("Sunday", ex.Message);
    }

    [Fact]
    public void Book_with_inactive_doctor_is_rejected()
    {
        var doctor = TestData.Doctor();
        doctor.Deactivate();

        Assert.Throws<DomainException>(() =>
            Appointment.Book(TestData.Patient(), doctor, TestData.TomorrowAt(10), "Check-up", Now));
    }

    [Fact]
    public void Book_without_reason_is_rejected()
    {
        Assert.Throws<DomainException>(() =>
            Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "  ", Now));
    }

    [Fact]
    public void Cancel_requires_a_reason_and_sets_status()
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "Check-up", Now);

        Assert.Throws<DomainException>(() => appointment.Cancel("", Now));

        appointment.Cancel("Patient travelling", Now);
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        Assert.Equal("Patient travelling", appointment.CancellationReason);
    }

    [Fact]
    public void Complete_before_start_time_is_rejected()
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "Check-up", Now);

        Assert.Throws<DomainException>(() => appointment.Complete("Notes", Now));
    }

    [Fact]
    public void Complete_after_start_saves_notes()
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "Check-up", Now);

        appointment.Complete("BP normal", TestData.TomorrowAt(10, 15));

        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        Assert.Equal("BP normal", appointment.Notes);
    }

    [Fact]
    public void Cancelled_appointment_cannot_be_completed_or_marked_no_show()
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "Check-up", Now);
        appointment.Cancel("Clinic closed", Now);

        Assert.Throws<DomainException>(() => appointment.Complete(null, TestData.TomorrowAt(11)));
        Assert.Throws<DomainException>(() => appointment.MarkNoShow(TestData.TomorrowAt(11)));
    }

    [Fact]
    public void No_show_is_only_allowed_after_the_start_time()
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "Check-up", Now);

        Assert.Throws<DomainException>(() => appointment.MarkNoShow(TestData.TomorrowAt(9, 59)));

        appointment.MarkNoShow(TestData.TomorrowAt(10, 30));
        Assert.Equal(AppointmentStatus.NoShow, appointment.Status);
    }

    [Theory]
    [InlineData(9, 40, 10, 0, false)]  // ends exactly when ours starts
    [InlineData(10, 20, 10, 40, false)] // starts exactly when ours ends
    [InlineData(9, 50, 10, 10, true)]
    [InlineData(10, 0, 10, 20, true)]
    public void Overlaps_detects_time_clashes(int h1, int m1, int h2, int m2, bool expected)
    {
        var appointment = Appointment.Book(TestData.Patient(), TestData.Doctor(), TestData.TomorrowAt(10), "Check-up", Now);

        Assert.Equal(expected, appointment.Overlaps(TestData.TomorrowAt(h1, m1), TestData.TomorrowAt(h2, m2)));
    }
}
