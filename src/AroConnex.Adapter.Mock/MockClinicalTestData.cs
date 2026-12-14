using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using System.Globalization;

namespace AroConnex.Adapter.Mock;

/// <summary>
/// Deterministic, entirely synthetic clinical data used by the in-memory mock adapters.
/// The IDs are intentionally namespaced so existing sample resources are not overwritten.
/// </summary>
internal static class MockClinicalTestData
{
    private const string MrnSystem = "https://aroconnex.tech/mrn";
    private const string ObservationIdentifierSystem = "https://aroconnex.tech/observation-id";
    private const string CategorySystem = "http://terminology.hl7.org/CodeSystem/observation-category";
    private const string LoincSystem = "http://loinc.org";
    private const string UcumSystem = "http://unitsofmeasure.org";

    private static readonly (string Given, string Family, AdministrativeGender Gender, string BirthDate)[] Demographics =
    [
        ("Maya", "Bennett", AdministrativeGender.Female, "1988-04-12"),
        ("Ethan", "Coleman", AdministrativeGender.Male, "1976-09-23"),
        ("Nora", "Patel", AdministrativeGender.Female, "1995-01-08"),
        ("Lucas", "Reed", AdministrativeGender.Male, "1969-06-17"),
        ("Amara", "Brooks", AdministrativeGender.Female, "1982-11-30"),
        ("Caleb", "Foster", AdministrativeGender.Male, "2001-03-05"),
        ("Leila", "Morgan", AdministrativeGender.Female, "1990-07-19"),
        ("Owen", "Hayes", AdministrativeGender.Male, "1958-12-02"),
        ("Zara", "Mitchell", AdministrativeGender.Female, "1972-02-14"),
        ("Noah", "Perry", AdministrativeGender.Male, "1985-10-26")
    ];

    private sealed record Metric(
        string Category,
        string Code,
        string Display,
        string Unit,
        string UcumCode,
        decimal Baseline,
        decimal Step,
        decimal Minimum,
        decimal Maximum,
        decimal ReferenceLow,
        decimal ReferenceHigh);

    private static readonly Metric[] Metrics =
    [
        new("vital-signs", "8867-4", "Heart rate", "beats/min", "/min", 72m, 1m, 58m, 96m, 60m, 100m),
        new("vital-signs", "9279-1", "Respiratory rate", "breaths/min", "/min", 16m, 0.5m, 12m, 20m, 12m, 20m),
        new("vital-signs", "8310-5", "Body temperature", "°C", "Cel", 36.8m, 0.1m, 36.1m, 37.5m, 36.1m, 37.5m),
        new("vital-signs", "8480-6", "Systolic blood pressure", "mmHg", "mm[Hg]", 120m, 2m, 104m, 138m, 90m, 120m),
        new("vital-signs", "8462-4", "Diastolic blood pressure", "mmHg", "mm[Hg]", 78m, 1m, 64m, 88m, 60m, 80m),
        new("vital-signs", "59408-5", "Oxygen saturation", "%", "%", 98m, 0.2m, 95m, 100m, 95m, 100m),
        new("vital-signs", "8302-2", "Body height", "cm", "cm", 170m, 0.5m, 150m, 190m, 140m, 210m),
        new("vital-signs", "29463-7", "Body weight", "kg", "kg", 72m, 0.8m, 48m, 105m, 40m, 120m),
        new("vital-signs", "39156-5", "Body mass index", "kg/m²", "kg/m2", 24.5m, 0.2m, 18m, 32m, 18.5m, 24.9m),
        new("laboratory", "2345-7", "Glucose", "mg/dL", "mg/dL", 96m, 2m, 75m, 125m, 70m, 99m),
        new("laboratory", "4548-4", "Hemoglobin A1c", "%", "%", 5.4m, 0.05m, 4.6m, 6.4m, 4.0m, 5.6m),
        new("laboratory", "718-7", "Hemoglobin", "g/dL", "g/dL", 14m, 0.1m, 11m, 16m, 12m, 17.5m),
        new("laboratory", "2093-3", "Total cholesterol", "mg/dL", "mg/dL", 182m, 3m, 130m, 230m, 125m, 200m),
        new("laboratory", "2085-9", "HDL cholesterol", "mg/dL", "mg/dL", 54m, 1m, 38m, 78m, 40m, 60m),
        new("laboratory", "13457-7", "LDL cholesterol", "mg/dL", "mg/dL", 104m, 2m, 65m, 145m, 0m, 100m),
        new("laboratory", "2571-8", "Triglycerides", "mg/dL", "mg/dL", 128m, 3m, 60m, 190m, 0m, 150m),
        new("laboratory", "2160-0", "Creatinine", "mg/dL", "mg/dL", 0.9m, 0.02m, 0.55m, 1.25m, 0.6m, 1.3m),
        new("laboratory", "3094-0", "Blood urea nitrogen", "mg/dL", "mg/dL", 14m, 0.3m, 7m, 22m, 7m, 20m),
        new("laboratory", "2951-2", "Sodium", "mmol/L", "mmol/L", 140m, 0.5m, 135m, 145m, 135m, 145m),
        new("laboratory", "2823-3", "Potassium", "mmol/L", "mmol/L", 4.2m, 0.05m, 3.5m, 5.1m, 3.5m, 5.1m),
        new("laboratory", "6690-2", "White blood cell count", "10^3/µL", "10*3/uL", 6.5m, 0.1m, 4m, 10m, 4m, 11m),
        new("laboratory", "777-3", "Platelet count", "10^3/µL", "10*3/uL", 250m, 3m, 150m, 400m, 150m, 400m),
    ];

    public static IEnumerable<Patient> CreatePatients()
    {
        for (var index = 0; index < Demographics.Length; index++)
        {
            var item = Demographics[index];
            var sequence = index + 1;
            yield return new Patient
            {
                Id = $"patient-test-{sequence:000}",
                Active = true,
                Gender = item.Gender,
                BirthDate = item.BirthDate,
                Name =
                [
                    new HumanName
                    {
                        Use = HumanName.NameUse.Official,
                        Family = item.Family,
                        Given = [item.Given]
                    }
                ],
                Identifier =
                [
                    new Identifier
                    {
                        System = MrnSystem,
                        Value = $"TEST-MRN-{sequence:000}"
                    }
                ]
            };
        }
    }

    public static IEnumerable<Observation> CreateObservations()
    {
        // Fixed reference date keeps the fixture deterministic and spreads each
        // patient's observations over approximately the preceding 12 months.
        var end = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

        for (var patientIndex = 0; patientIndex < Demographics.Length; patientIndex++)
        {
            var patientId = $"patient-test-{patientIndex + 1:000}";

            for (var observationIndex = 0; observationIndex < 100; observationIndex++)
            {
                var metric = Metrics[observationIndex % Metrics.Length];
                var variation = ((patientIndex * 3 + observationIndex * 7) % 9) - 4;
                var value = Math.Clamp(
                    metric.Baseline + variation * metric.Step,
                    metric.Minimum,
                    metric.Maximum);
                value = decimal.Round(value, 2, MidpointRounding.AwayFromZero);

                var effective = end.AddDays(-360 + observationIndex * 3.6)
                    .AddMinutes(patientIndex * 7 + observationIndex % 17);
                var sequence = observationIndex + 1;
                var id = $"observation-test-{patientIndex + 1:000}-{sequence:000}";

                yield return new Observation
                {
                    Id = id,
                    Identifier =
                    [
                        new Identifier
                        {
                            System = ObservationIdentifierSystem,
                            Value = $"TEST-OBS-{patientIndex + 1:000}-{sequence:000}"
                        }
                    ],
                    Status = observationIndex % 10 == 0
                        ? ObservationStatus.Preliminary
                        : ObservationStatus.Final,
                    Category =
                    [
                        new CodeableConcept
                        {
                            Coding =
                            [
                                new Coding
                                {
                                    System = CategorySystem,
                                    Code = metric.Category,
                                    Display = metric.Category == "vital-signs" ? "Vital Signs" : "Laboratory"
                                }
                            ],
                            Text = metric.Category == "vital-signs" ? "Vital Signs" : "Laboratory"
                        }
                    ],
                    Code = new CodeableConcept
                    {
                        Coding =
                        [
                            new Coding
                            {
                                System = LoincSystem,
                                Code = metric.Code,
                                Display = metric.Display
                            }
                        ],
                        Text = metric.Display
                    },
                    Subject = new ResourceReference($"Patient/{patientId}"),
                    Effective = new FhirDateTime(effective.ToString("O", CultureInfo.InvariantCulture)),
                    Issued = effective.AddMinutes(5),
                    Value = new Quantity(value, metric.Unit)
                    {
                        System = UcumSystem,
                        Code = metric.UcumCode
                    },
                    ReferenceRange =
                    [
                        new Observation.ReferenceRangeComponent
                        {
                            Low = new Quantity(metric.ReferenceLow, metric.Unit)
                            {
                                System = UcumSystem,
                                Code = metric.UcumCode
                            },
                            High = new Quantity(metric.ReferenceHigh, metric.Unit)
                            {
                                System = UcumSystem,
                                Code = metric.UcumCode
                            },
                            Text = "Synthetic demonstration reference range; not for clinical use."
                        }
                    ]
                };
            }
        }

        // A distinct fasting-glucose concept is added after the original 100
        // observations so existing fixture IDs and report result references remain stable.
        for (var patientIndex = 0; patientIndex < Demographics.Length; patientIndex++)
        {
            var effective = end.AddDays(-1).AddHours(patientIndex);
            var value = 88m + (patientIndex % 8) * 2m;
            var patientId = $"patient-test-{patientIndex + 1:000}";
            var sequence = 101;

            yield return new Observation
            {
                Id = $"observation-test-{patientIndex + 1:000}-{sequence:000}",
                Identifier =
                [
                    new Identifier
                    {
                        System = ObservationIdentifierSystem,
                        Value = $"TEST-OBS-{patientIndex + 1:000}-{sequence:000}"
                    }
                ],
                Status = ObservationStatus.Final,
                Category =
                [
                    new CodeableConcept
                    {
                        Coding = [new Coding(CategorySystem, "laboratory", "Laboratory")],
                        Text = "Laboratory"
                    }
                ],
                Code = new CodeableConcept
                {
                    Coding = [new Coding(LoincSystem, "1558-6", "Fasting glucose")],
                    Text = "Fasting glucose"
                },
                Subject = new ResourceReference($"Patient/{patientId}"),
                Effective = new FhirDateTime(effective.ToString("O", CultureInfo.InvariantCulture)),
                Issued = effective.AddMinutes(5),
                Value = new Quantity(value, "mg/dL")
                {
                    System = UcumSystem,
                    Code = "mg/dL"
                },
                ReferenceRange =
                [
                    new Observation.ReferenceRangeComponent
                    {
                        Low = new Quantity(70m, "mg/dL") { System = UcumSystem, Code = "mg/dL" },
                        High = new Quantity(99m, "mg/dL") { System = UcumSystem, Code = "mg/dL" },
                        Text = "Synthetic demonstration reference range; not for clinical use."
                    }
                ]
            };
        }
    }

    private sealed record ReportDefinition(
        string Category,
        string Code,
        string Display,
        string Conclusion,
        int ObservationStart,
        int ObservationCount);

    private static readonly ReportDefinition[] ReportDefinitions =
    [
        new("LAB", "58410-2", "Complete blood count panel", "CBC results are within expected synthetic reference patterns.", 21, 2),
        new("LAB", "24323-8", "Comprehensive metabolic panel", "Electrolytes, renal markers and glucose reviewed; no critical synthetic abnormalities.", 10, 11),
        new("LAB", "24321-2", "Basic metabolic panel", "Basic metabolic markers reviewed and clinically plausible.", 17, 4),
        new("LAB", "57698-3", "Lipid panel", "Lipid profile reviewed; values are synthetic and suitable for interface testing.", 13, 4),
        new("LAB", "24325-3", "Hepatic function panel", "Liver chemistry results reviewed without a critical synthetic finding.", 17, 4),
        new("LAB", "24362-6", "Renal function panel", "Renal function markers reviewed.", 17, 4),
        new("LAB", "3016-3", "Thyroid function panel", "Thyroid screening report for demonstration.", 1, 3),
        new("LAB", "4548-4", "Hemoglobin A1c", "Glycemic monitoring result reviewed.", 11, 1),
        new("LAB", "24357-6", "Urinalysis panel", "Urinalysis screening report; no critical synthetic finding.", 1, 3),
        new("LAB", "34714-6", "Coagulation studies", "Coagulation screening results reviewed.", 1, 2),
        new("OTH", "11524-6", "ECG study", "Synthetic ECG report: sinus rhythm; correlate clinically.", 1, 1),
        new("RAD", "93306-1", "Echocardiogram study", "Synthetic echocardiogram report: left ventricular systolic function preserved.", 1, 2),
        new("RAD", "36643-5", "Chest X-ray study", "Synthetic chest radiograph: no acute cardiopulmonary process identified.", 1, 2),
        new("RAD", "24627-2", "Ultrasound study", "Synthetic ultrasound report with no acute finding.", 1, 2),
        new("RAD", "24727-0", "CT scan study", "Synthetic CT report; no acute finding described.", 1, 2),
        new("RAD", "24725-4", "MRI study", "Synthetic MRI report; no acute finding described.", 1, 2),
        new("LAB", "58410-2", "Complete blood count panel", "Follow-up CBC reviewed; stable synthetic values.", 21, 2),
        new("LAB", "24323-8", "Comprehensive metabolic panel", "Follow-up metabolic panel reviewed; stable synthetic values.", 10, 10),
        new("LAB", "57698-3", "Lipid panel", "Follow-up lipid profile reviewed.", 13, 4),
        new("LAB", "4548-4", "Hemoglobin A1c", "Follow-up HbA1c result reviewed.", 11, 1)
    ];

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };

    public static IEnumerable<DiagnosticReport> CreateDiagnosticReports()
    {
        var end = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
        for (var patientIndex = 0; patientIndex < Demographics.Length; patientIndex++)
        {
            var patientId = $"patient-test-{patientIndex + 1:000}";
            // Five repetitions of the 20 report types provide five full
            // _count=20 pages per patient for pagination verification.
            for (var reportIndex = 0; reportIndex < 100; reportIndex++)
            {
                var definition = ReportDefinitions[reportIndex % ReportDefinitions.Length];
                var effective = end.AddDays(-360 + reportIndex * 3.6)
                    .AddHours(patientIndex * 2 + reportIndex % 5);
                var status = (reportIndex % 10) switch
                {
                    0 => DiagnosticReport.DiagnosticReportStatus.Preliminary,
                    1 => DiagnosticReport.DiagnosticReportStatus.Amended,
                    _ => DiagnosticReport.DiagnosticReportStatus.Final
                };
                var resultReferences = Enumerable.Range(0, definition.ObservationCount)
                    .Select(offset => 1 + ((definition.ObservationStart - 1 + offset) % 100))
                    .Distinct()
                    .Select(observationNumber => new ResourceReference(
                        $"Observation/observation-test-{patientIndex + 1:000}-{observationNumber:000}"))
                    .ToList();

                yield return new DiagnosticReport
                {
                    Id = $"diagnosticreport-test-{patientIndex + 1:000}-{reportIndex + 1:000}",
                    Status = status,
                    Category = [CodedConcept("http://terminology.hl7.org/CodeSystem/v2-0074",
                        definition.Category, definition.Category == "LAB" ? "Laboratory" :
                        definition.Category == "RAD" ? "Radiology" : "Other")],
                    Code = CodedConcept(LoincSystem, definition.Code, definition.Display),
                    Subject = new ResourceReference($"Patient/{patientId}"),
                    Effective = new FhirDateTime(effective.ToString("O", CultureInfo.InvariantCulture)),
                    Issued = effective.AddMinutes(15),
                    Performer = [new ResourceReference(reportIndex % 2 == 0
                        ? "Organization/organization-003"
                        : "Organization/organization-004")],
                    ResultsInterpreter = [new ResourceReference(reportIndex % 2 == 0
                        ? "PractitionerRole/role-pathologist-001"
                        : "PractitionerRole/role-pathologist-002")],
                    Specimen = [new ResourceReference($"Specimen/specimen-test-{patientIndex + 1:000}")],
                    Result = resultReferences,
                    Conclusion = definition.Conclusion
                };
            }
        }
    }

}
