
using AroConnex.Adapter.Abstractions;
using AroConnex.Adapter.Mock;
using AroConnex.Api.Fhir;
using Hl7.Fhir.Model;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AroConnex.Tests;

public sealed class SearchMatchingTests
{
    [Theory]
    [InlineData("Jane Smith", "jane", true)]
    [InlineData("Jane Smith", "JANE", true)]
    [InlineData("José Smith", "jose", true)]
    [InlineData("Heart-Rate Monitor", "heart rate", false)]
    [InlineData("Jane Smith", "smith", false)]
    [InlineData("Jane Smith", "janet", false)]
    [InlineData(null, "jane", false)]
    [InlineData("Jane Smith", "", true)]
    [InlineData("Jane Smith", null, true)]
    public void MatchesString_UsesCaseInsensitivePrefix(
        string? actual,
        string? search,
        bool expected)
    {
        Assert.Equal(
            expected,
            MedicationSearchMatcher.MatchesString(actual, search));
    }

    [Fact]
    public void MatchesToken_MatchesExactSystemAndCode()
    {
        var concept = new CodeableConcept();
        concept.Coding.Add(new Coding("http://loinc.org", "8867-4"));

        Assert.True(MedicationSearchMatcher.MatchesToken(
            concept, "http://loinc.org", "8867-4"));

        Assert.False(MedicationSearchMatcher.MatchesToken(
            concept, "http://snomed.info/sct", "8867-4"));

        Assert.False(MedicationSearchMatcher.MatchesToken(
            concept, "http://loinc.org", "8867"));

        Assert.False(MedicationSearchMatcher.MatchesToken(
            concept, "http://loinc.org", "8867-4-extra"));
    }

    [Fact]
    public void MatchesToken_SupportsSystemOnlyAndCodeOnlySearches()
    {
        var concept = new CodeableConcept();
        concept.Coding.Add(new Coding("http://loinc.org", "8867-4"));

        Assert.True(MedicationSearchMatcher.MatchesToken(
            concept, "http://loinc.org", null));

        Assert.True(MedicationSearchMatcher.MatchesToken(
            concept, null, "8867-4"));

        Assert.False(MedicationSearchMatcher.MatchesToken(
            concept, "http://snomed.info/sct", null));

        Assert.False(MedicationSearchMatcher.MatchesToken(
            concept, null, "8867"));
    }

    [Fact]
    public void MatchesToken_IgnoresSearchWhenBothComponentsAreAbsent()
    {
        var concept = new CodeableConcept();

        Assert.True(MedicationSearchMatcher.MatchesToken(
            concept, null, null));
    }

    [Fact]
    public void TryParseToken_ParsesCodeSystemAndPartialTokens()
    {
        Assert.True(FhirSearchParameterParsing.TryParseToken(
            "8867-4", out var systemOnlyCode, out var codeOnly));

        Assert.Null(systemOnlyCode);
        Assert.Equal("8867-4", codeOnly);

        Assert.True(FhirSearchParameterParsing.TryParseToken(
            "http://loinc.org|8867-4", out var system, out var code));

        Assert.Equal("http://loinc.org", system);
        Assert.Equal("8867-4", code);

        Assert.True(FhirSearchParameterParsing.TryParseToken(
            "|8867-4", out var omittedSystem, out var partialCode));

        Assert.Null(omittedSystem);
        Assert.Equal("8867-4", partialCode);

        Assert.True(FhirSearchParameterParsing.TryParseToken(
            "http://loinc.org|", out var partialSystem, out var omittedCode));

        Assert.Equal("http://loinc.org", partialSystem);
        Assert.Null(omittedCode);
    }

    [Theory]
    [InlineData("system|code|extra")]
    [InlineData("|")]
    public void TryParseToken_RejectsMalformedTokens(string token)
    {
        Assert.False(FhirSearchParameterParsing.TryParseToken(
            token, out _, out _));
    }

    [Fact]
    public void TryParseToken_WithExpectedSystem_RejectsDifferentSystem()
    {
        Assert.False(FhirSearchParameterParsing.TryParseToken(
            "http://snomed.info/sct|123",
            "http://loinc.org",
            out _,
            out _));

        Assert.True(FhirSearchParameterParsing.TryParseToken(
            "8867-4",
            "http://loinc.org",
            out var system,
            out var code));

        Assert.Null(system);
        Assert.Equal("8867-4", code);
    }

    [Theory]
    [InlineData("2025-02-01", DateSearchOperator.Equal)]
    [InlineData("eq2025-02-01", DateSearchOperator.Equal)]
    [InlineData("ne2025-02-01", DateSearchOperator.NotEqual)]
    [InlineData("gt2025-02-01", DateSearchOperator.GreaterThan)]
    [InlineData("ge2025-02-01", DateSearchOperator.GreaterThanOrEqual)]
    [InlineData("lt2025-02-01", DateSearchOperator.LessThan)]
    [InlineData("le2025-02-01", DateSearchOperator.LessThanOrEqual)]
    [InlineData("sa2025-02-01", DateSearchOperator.StartsAfter)]
    [InlineData("eb2025-02-01", DateSearchOperator.EndsBefore)]
    public void TryParseDate_MapsSupportedPrefixes(
        string search,
        DateSearchOperator expectedOperator)
    {
        Assert.True(FhirSearchParameterParsing.TryParseDate(
            search, out var criteria));

        Assert.NotNull(criteria);
        Assert.Equal(expectedOperator, criteria!.Operator);
    }

    [Theory]
    [InlineData("ap2025-02-01")]
    [InlineData("gt")]
    [InlineData("2025-02-30")]
    [InlineData("not-a-date")]
    public void TryParseDate_RejectsUnsupportedOrInvalidValues(string search)
    {
        Assert.False(FhirSearchParameterParsing.TryParseDate(
            search, out var criteria));

        Assert.Null(criteria);
    }

    [Fact]
    public void TryParseDate_IgnoresEmptySearch()
    {
        Assert.True(FhirSearchParameterParsing.TryParseDate(
            "", out var criteria));

        Assert.Null(criteria);
    }

    [Fact]
    public void MatchesDate_UsesRangeOperatorSemantics()
    {
        Assert.True(FhirSearchParameterParsing.TryParseDate(
            "eq2025-02-01", out var equalCriteria));

        Assert.True(FhirSearchParameterParsing.TryParseDate(
            "gt2025-02-01", out var greaterThanCriteria));

        Assert.True(DateSearchRangeParser.TryParse(
            "2025-02-01", out var exactDayRange));

        Assert.True(DateSearchRangeParser.TryParse(
            "2025-02-02", out var followingDayRange));

        Assert.True(DateSearchMatcher.Matches(
            equalCriteria, exactDayRange));

        Assert.False(DateSearchMatcher.Matches(
            equalCriteria, followingDayRange));

        Assert.True(DateSearchMatcher.Matches(
            greaterThanCriteria, followingDayRange));
    }
}
