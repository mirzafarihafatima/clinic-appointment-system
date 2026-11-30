using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

internal sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("patients");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(p => p.LastName).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Phone).HasMaxLength(20).IsRequired();
        builder.Property(p => p.Email).HasMaxLength(200);
        builder.Property(p => p.Gender).HasConversion<string>().HasMaxLength(10);
        builder.Property(p => p.RegisteredAt).HasColumnType("timestamp without time zone");

        // Computed in C#, not stored.
        builder.Ignore(p => p.FullName);
        builder.Ignore(p => p.MedicalRecordNumber);

        builder.HasIndex(p => p.Phone);
        builder.HasIndex(p => new { p.LastName, p.FirstName });
    }
}

internal sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("doctors");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.FullName).HasMaxLength(150).IsRequired();
        builder.Property(d => d.Specialization).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Phone).HasMaxLength(20).IsRequired();
        builder.Property(d => d.Email).HasMaxLength(200);
        builder.Property(d => d.WeeklyOffDay).HasConversion<string>().HasMaxLength(10);
    }
}

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments");
        builder.HasKey(a => a.Id);

        // Times are stored as clinic local time, so no time zone conversion is applied.
        builder.Property(a => a.Start).HasColumnType("timestamp without time zone");
        builder.Property(a => a.End).HasColumnType("timestamp without time zone");
        builder.Property(a => a.CreatedAt).HasColumnType("timestamp without time zone");

        builder.Property(a => a.Reason).HasMaxLength(500).IsRequired();
        builder.Property(a => a.Notes).HasMaxLength(2000);
        builder.Property(a => a.CancellationReason).HasMaxLength(500);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Doctor)
            .WithMany()
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Safety net against double booking when two users book the same slot at the same moment:
        // a doctor can have only one *scheduled* appointment starting at a given time.
        builder.HasIndex(a => new { a.DoctorId, a.Start })
            .IsUnique()
            .HasFilter($"\"Status\" = '{nameof(AppointmentStatus.Scheduled)}'")
            .HasDatabaseName("ux_appointments_doctor_start_scheduled");

        builder.HasIndex(a => a.Start);
        builder.HasIndex(a => a.PatientId);
    }
}
