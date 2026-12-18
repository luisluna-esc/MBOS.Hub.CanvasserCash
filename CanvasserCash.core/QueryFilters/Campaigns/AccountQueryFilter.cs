namespace CanvasserCash.core.QueryFilters.Campaigns;

/// <summary>
/// Filtro de la cuenta individual, del ranking por equipos y del dashboard. Sin campaña se usa
/// la campaña activa más reciente.
/// </summary>
public class AccountQueryFilter
{
    public long? CampaignId { get; set; }
    public long? TeamId { get; set; }
}
