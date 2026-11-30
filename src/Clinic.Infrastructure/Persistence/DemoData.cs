using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence;

/// <summary>
/// Builds a realistic set of demo records around the current date.
/// All names, phone numbers and emails are made up.
/// </summary>
internal static class DemoData
{
    public static (Doctor[] Doctors, Patient[] Patients, List<Appointment> Appointments) Create(DateTime now)
    {
        var doctors = new[]
        {
            Doctor.Create("Dr. Ayesha Khan", "Cardiology", "0300-1111001", "ayesha.khan@democlinic.test", new(9, 0), new(13, 0), 20),
            Doctor.Create("Dr. Bilal Ahmed", "General Medicine", "0300-1111002", "bilal.ahmed@democlinic.test", new(9, 0), new(17, 0), 15),
            Doctor.Create("Dr. Sana Malik", "Pediatrics", "0300-1111003", null, new(10, 0), new(16, 0), 20, DayOfWeek.Friday),
            Doctor.Create("Dr. Usman Raza", "Orthopedics", "0300-1111004", null, new(14, 0), new(20, 0), 30),
        };

        var patients = new[]
        {
            Patient.Register("Ali", "Hassan", new(1985, 3, 12), Gender.Male, "0312-5550101", "ali.hassan@example.com", now),
            Patient.Register("Fatima", "Noor", new(1992, 7, 4), Gender.Female, "0321-5550102", null, now),
            Patient.Register("Hamza", "Siddiqui", new(2016, 11, 20), Gender.Male, "0333-5550103", null, now),
            Patient.Register("Zainab", "Qureshi", new(1978, 1, 30), Gender.Female, "0345-5550104", "zainab.q@example.com", now),
            Patient.Register("Omar", "Farooq", new(1960, 9, 15), Gender.Male, "0300-5550105", null, now),
            Patient.Register("Mariam", "Javed", new(2001, 5, 8), Gender.Female, "0311-5550106", "mariam.j@example.com", now),
            Patient.Register("Imran", "Shah", new(1995, 12, 1), Gender.Male, "0322-5550107", null, now),
            Patient.Register("Hira", "Baig", new(1988, 8, 22), Gender.Female, "0334-5550108", null, now),
            Patient.Register("Ahmed", "Raza", new(1972, 4, 17), Gender.Male, "0301-5550109", null, now),
            Patient.Register("Sadia", "Iqbal", new(1999, 10, 3), Gender.Female, "0313-5550110", "sadia.i@example.com", now),
            Patient.Register("Yusuf", "Memon", new(2012, 6, 25), Gender.Male, "0335-5550111", null, now),
            Patient.Register("Nadia", "Hussain", new(1983, 2, 14), Gender.Female, "0346-5550112", null, now),
        };

        var reasons = new[]
        {
            "Follow-up visit", "Chest pain review", "Fever and cough", "Routine check-up",
            "Knee pain", "Blood pressure monitoring", "Vaccination", "Lab results discussion"
        };

        var appointments = new List<Appointment>();
        var random = new Random(42); // fixed seed so the demo data looks similar every time
        var patientBusy = new HashSet<(Patient, DateTime)>();

        // From one week ago until one week ahead.
        for (var dayOffset = -7; dayOffset <= 7; dayOffset++)
        {
            var date = DateOnly.FromDateTime(now).AddDays(dayOffset);

            foreach (var doctor in doctors)
            {
                var slots = doctor.GenerateSlots(date).ToList();
                if (slots.Count == 0) continue;

                var count = random.Next(1, Math.Min(4, slots.Count) + 1);
                foreach (var start in slots.OrderBy(_ => random.Next()).Take(count))
                {
                    var patient = patients[random.Next(patients.Length)];
                    if (!patientBusy.Add((patient, start)))
                        continue;

                    var reason = reasons[random.Next(reasons.Length)];

                    // Book "as if" it was done a day earlier, so past appointments are allowed.
                    var appointment = Appointment.Book(patient, doctor, start, reason, start.AddDays(-1));

                    if (appointment.End <= now)
                    {
                        // Past appointments: most were completed, a few were missed or cancelled.
                        var roll = random.Next(10);
                        if (roll < 7) appointment.Complete("Patient examined. Advice given.", appointment.End);
                        else if (roll < 9) appointment.MarkNoShow(appointment.End);
                        else appointment.Cancel("Patient called to cancel.", start.AddHours(-3));
                    }
                    else if (random.Next(12) == 0 && start > now.AddHours(3))
                    {
                        appointment.Cancel("Doctor unavailable.", now);
                    }

                    appointments.Add(appointment);
                }
            }
        }

        return (doctors, patients, appointments);
    }
}
