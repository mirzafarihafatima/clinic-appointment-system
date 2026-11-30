using System.Reflection;
using Clinic.Domain.Common;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.UnitTests.Fakes;

/// <summary>Builders for valid test objects, so each test only states what matters to it.</summary>
internal static class TestData
{
    // Monday 1 June 2026, 08:00 — a fixed "now" keeps tests repeatable.
    public static readonly DateTime Now = new(2026, 6, 1, 8, 0, 0);
    public static readonly DateOnly Tomorrow = DateOnly.FromDateTime(Now).AddDays(1); // Tuesday

    public static DateTime TomorrowAt(int hour, int minute = 0) => Tomorrow.ToDateTime(new TimeOnly(hour, minute));

    /// <summary>Works 09:00–13:00 in 20-minute slots, off on Sundays.</summary>
    public static Doctor Doctor(int id = 1, string name = "Dr. Test") =>
        WithId(global::Clinic.Domain.Entities.Doctor.Create(name, "Cardiology", "0300-1234567", null, new(9, 0), new(13, 0), 20), id);

    public static Patient Patient(int id = 1, string firstName = "Ali") =>
        WithId(global::Clinic.Domain.Entities.Patient.Register(firstName, "Hassan", new(1990, 1, 15), Gender.Male, "0312-7654321", null, Now), id);

    public static T WithId<T>(T entity, int id) where T : Entity
    {
        typeof(Entity).GetProperty(nameof(Entity.Id), BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
        return entity;
    }
}
