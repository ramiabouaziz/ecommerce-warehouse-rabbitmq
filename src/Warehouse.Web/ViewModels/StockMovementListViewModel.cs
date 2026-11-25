
using Warehouse.Web.Models;

namespace Warehouse.Web.ViewModels;

public class StockMovementListViewModel
{
    public List<StockMovement> Movements { get; set; } = [];

    public string? Search { get; set; }

    public string? MovementType { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int TotalMovements { get; set; }

    public int InboundMovements { get; set; }

    public int OutboundMovements { get; set; }

    public int AdjustmentMovements { get; set; }
}
