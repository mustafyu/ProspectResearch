namespace ProspectResearch.Core.Nav;

/// <summary>
/// One NAV job ad the collector has already checked: one row in the "SeenJobAds" table. Every new ad costs
/// a request (the org number is only in the ad's own entry) and most ads aren't from contractors, so this
/// list makes sure no ad is fetched twice. It also tells the next run where to continue in NAV's feed.
/// Only the ad's ID and two times are kept: nothing about the ad or the people in it.
/// </summary>
public class SeenJobAd
{
    /// <summary>NAV's ID for the ad (a uuid). The key.</summary>
    public string Uuid { get; set; } = "";

    /// <summary>When NAV last changed the ad, as the feed said (UTC). The next run starts the feed from here.</summary>
    public DateTime FeedModifiedAt { get; set; }

    /// <summary>When we checked it (UTC). Rows older than SeenJobAdStore.KeepFor are removed.</summary>
    public DateTime SeenAt { get; set; }
}
