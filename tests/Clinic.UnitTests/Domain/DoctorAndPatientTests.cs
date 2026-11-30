using Clinic.Domain.Common;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Clinic.UnitTests.Fakes;

namespace Clinic.UnitTests.Domain;

public class DoctorTests
{
    [Fact]
    public void GenerateSlots_returns_every_slot_in_working_hours()
    {
        var slots = TestData.Doctor().GenerateSlots(TestData.Tomorrow).ToList();

        // 09:00–13:00 in 20-minute steps = 12 slots, the last one starting at 12:40.
        Assert.Equal(12, slots.Count);
        Assert.Equal(TestData.TomorrowAt(9), slots[0]);
        Assert.Equal(TestData.TomorrowAt(12, 40), slots[^1]);
    }

    [Fact]
    public void GenerateSlots_is_empty_on_weekly_off_day()
    {
        Assert.Empty(TestData.Doctor().GenerateSlots(new DateOnly(2026, 6, 7))); // Sunday
    }

    [Fact]
    public void Working_day_must_end_after_it_starts()
    {
        Assert.Throws<DomainException>(() =>
            Doctor.Create("Dr. X", "ENT", "0300-1234567", null, new(17, 0), new(9, 0), 15));
    }

    [Fact]
    public void Slot_length_must_be_reasonable()
    {
        Assert.Throws<DomainException>(() =>
            Doctor.Create("Dr. X", "ENT", "0300-1234567", null, new(9, 0), new(17, 0), 2));
    }
}

public class PatientTests
{
    [Fact]
    public void Register_trims_names_and_calculates_age()
    {
        var patient = Patient.Register("  Sara ", " Ahmed ", new(1990, 6, 2), Gender.Female, "0300-1234567", null, TestData.Now);

        Assert.Equal("Sara Ahmed", patient.FullName);
        Assert.Equal(35, patient.AgeOn(new DateOnly(2026, 6, 1)));  // birthday is tomorrow
        Assert.Equal(36, patient.AgeOn(new DateOnly(2026, 6, 2)));
    }

    [Fact]
    public void Date_of_birth_in_the_future_is_rejected()
    {
        Assert.Throws<DomainException>(() =>
            Patient.Register("Sara", "Ahmed", new(2030, 1, 1), Gender.Female, "0300-1234567", null, TestData.Now));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("123")]
    [InlineData("0300-12345678901234")]
    public void Invalid_phone_numbers_are_rejected(string phone)
    {
        Assert.Throws<DomainException>(() =>
            Patient.Register("Sara", "Ahmed", new(1990, 1, 1), Gender.Female, phone, null, TestData.Now));
    }

    [Theory]
    [InlineData("0300-1234567")]
    [InlineData("+92 300 1234567")]
    [InlineData("03001234567")]
    public void Common_phone_formats_are_accepted(string phone)
    {
        var patient = Patient.Register("Sara", "Ahmed", new(1990, 1, 1), Gender.Female, phone, null, TestData.Now);
        Assert.Equal(phone, patient.Phone);
    }

    [Fact]
    public void Invalid_email_is_rejected()
    {
        Assert.Throws<DomainException>(() =>
            Patient.Register("Sara", "Ahmed", new(1990, 1, 1), Gender.Female, "0300-1234567", "not-an-email", TestData.Now));
    }

    [Fact]
    public void Medical_record_number_is_padded_id()
    {
        Assert.Equal("MR-000042", TestData.Patient(id: 42).MedicalRecordNumber);
    }
}
