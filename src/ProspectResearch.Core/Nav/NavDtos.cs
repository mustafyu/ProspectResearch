using System.Text.Json.Serialization;

namespace ProspectResearch.Core.Nav;

// These classes mirror the JSON of NAV's job ad feed (pam-stilling-feed), with only the fields we use.
// [JsonPropertyName("...")] links each property to its name in the JSON. NavClient fills them;
// NavAdMapper turns an ad into our own TriggerEvent.
// On purpose, there's NO property for the ad's text or its contact persons (names, phones, emails):
// what isn't read can't be stored by mistake.

/// <summary>One page of the feed: up to 1,000 ads, oldest change first, and the address of the next page.</summary>
public class NavFeedPage
{
    // The next page, e.g. "/api/v1/feed/8ec7cc3c-...". Null (or a page without items) at the end.
    [JsonPropertyName("next_url")]
    public string? NextUrl { get; set; }

    [JsonPropertyName("items")]
    public List<NavFeedItem>? Items { get; set; }
}

/// <summary>One ad in the feed: its ID, when it last changed, and whether it's active.</summary>
public class NavFeedItem
{
    // The ad's ID (a uuid).
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    // Where its full entry is, e.g. "/api/v1/feedentry/{uuid}".
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    // When NAV last changed the ad: "2026-11-05T10:26:08.556291+01:00".
    [JsonPropertyName("date_modified")]
    public DateTimeOffset DateModified { get; set; }

    [JsonPropertyName("_feed_entry")]
    public NavFeedEntrySummary? Summary { get; set; }
}

/// <summary>The short summary in a feed item. "ACTIVE" ads are open; "INACTIVE" ones are closed or removed.</summary>
public class NavFeedEntrySummary
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

/// <summary>One ad's full entry (GET /api/v1/feedentry/{uuid}). Closed ads have no content.</summary>
public class NavAdEntry
{
    [JsonPropertyName("uuid")]
    public string? Uuid { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("ad_content")]
    public NavAdContent? Content { get; set; }
}

/// <summary>The parts of an ad we keep: title, employer, where, when, and the link to the ad.</summary>
public class NavAdContent
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("employer")]
    public NavEmployer? Employer { get; set; }

    [JsonPropertyName("workLocations")]
    public List<NavWorkLocation>? WorkLocations { get; set; }

    // When it was published: "2026-11-05T00:00:00+01:00".
    [JsonPropertyName("published")]
    public string? Published { get; set; }

    // The application deadline: usually "2026-11-26T00:00:00", but employers can also write "Snarest".
    [JsonPropertyName("applicationDue")]
    public string? ApplicationDue { get; set; }

    // The ad on arbeidsplassen.nav.no, for the website's "Sjekk" link.
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    // The occupation in several code lists (ESCO, JANZZ, STYRK08): we only read the STYRK08 code (E7e).
    [JsonPropertyName("categoryList")]
    public List<NavCategory>? Categories { get; set; }
}

/// <summary>One occupation code of an ad, e.g. type "STYRK08", code "7115".</summary>
public class NavCategory
{
    [JsonPropertyName("categoryType")]
    public string? Type { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }
}

/// <summary>The employer: its name and org number (usually the branch's, a sub-unit).</summary>
public class NavEmployer
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("orgnr")]
    public string? OrgNumber { get; set; }
}

/// <summary>Where the job is. County and municipality are names in capitals, e.g. "MØRE OG ROMSDAL".</summary>
public class NavWorkLocation
{
    [JsonPropertyName("county")]
    public string? County { get; set; }

    [JsonPropertyName("municipal")]
    public string? Municipality { get; set; }
}
