using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Mock;

public sealed class MockPractitionerRoleAdapter : IPractitionerRoleAdapter
{
    private readonly ConcurrentDictionary<string, PractitionerRole> _roles = new();

    public MockPractitionerRoleAdapter()
    {
        Add("role-lab-tech-001", "practitioner-004", "organization-003", "laboratory", "Laboratory technician", "laboratory-technician");
        Add("role-pathologist-001", "practitioner-005", "organization-003", "pathology", "Pathologist", "pathologist");
        Add("role-pathologist-002", "practitioner-002", "organization-004", "pathology", "Pathologist", "pathologist");
    }

    public System.Threading.Tasks.Task<PractitionerRole?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _roles.TryGetValue(id, out var role);
        return System.Threading.Tasks.Task.FromResult(role);
    }

    public System.Threading.Tasks.Task<IReadOnlyCollection<PractitionerRole>> SearchAsync(PractitionerRoleSearchCriteria? criteria = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var result = _roles.Values.Where(r => criteria is null ||
            (criteria.Active is null || r.Active == criteria.Active) &&
            RefMatches(r.Practitioner, criteria.Practitioner) &&
            RefMatches(r.Organization, criteria.Organization) &&
            ConceptMatches(r.Specialty, criteria.Specialty) &&
            ConceptMatches(r.Code, criteria.Role)).ToArray();
        return System.Threading.Tasks.Task.FromResult<IReadOnlyCollection<PractitionerRole>>(result);
    }

    public System.Threading.Tasks.Task<PractitionerRole> CreateAsync(PractitionerRole role, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        role.Id = Guid.NewGuid().ToString("N");
        _roles[role.Id] = role;
        return System.Threading.Tasks.Task.FromResult(role);
    }

    public System.Threading.Tasks.Task<PractitionerRole?> UpdateAsync(string id, PractitionerRole role, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!_roles.ContainsKey(id)) return System.Threading.Tasks.Task.FromResult<PractitionerRole?>(null);
        role.Id = id;
        _roles[id] = role;
        return System.Threading.Tasks.Task.FromResult<PractitionerRole?>(role);
    }

    private void Add(string id, string practitionerId, string organizationId, string specialty, string display, string code)
    {
        _roles[id] = new PractitionerRole
        {
            Id = id, Active = true,
            Practitioner = new ResourceReference($"Practitioner/{practitionerId}"),
            Organization = new ResourceReference($"Organization/{organizationId}"),
            Code = [new CodeableConcept("http://terminology.hl7.org/CodeSystem/practitioner-role", code, display)],
            Specialty = [new CodeableConcept("http://snomed.info/sct", specialty == "pathology" ? "394593009" : "394730007", specialty)],
            Period = new Period { Start = "2024-01-01" }
        };
    }

    private static bool RefMatches(ResourceReference? reference, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var value = reference?.Reference ?? string.Empty;
        return value.Equals(query, StringComparison.OrdinalIgnoreCase) ||
               value.EndsWith("/" + query, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ConceptMatches(IEnumerable<CodeableConcept> concepts, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var separator = query.IndexOf('|');
        var system = separator >= 0 ? query[..separator] : null;
        var token = separator >= 0 ? query[(separator + 1)..] : query;
        return concepts.Any(c => c.Text?.Contains(query, StringComparison.OrdinalIgnoreCase) == true ||
            c.Coding.Any(x => (system is null || x.System?.Equals(system, StringComparison.Ordinal) == true) &&
                              (x.Code?.Equals(token, StringComparison.OrdinalIgnoreCase) == true ||
                               x.Display?.Contains(token, StringComparison.OrdinalIgnoreCase) == true)));
    }
}
