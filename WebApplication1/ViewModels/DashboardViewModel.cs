namespace WebApplication1.ViewModels;

/// <summary>
/// Summary statistics displayed on the Home dashboard. Counts are read from
/// the seeded <c>ApplicationDbContext</c> so the KPI cards reflect live data.
/// </summary>
public class DashboardViewModel
{
    /// <summary>Total number of retail outlets.</summary>
    public int OutletsCount { get; set; }

    /// <summary>Number of service plans currently marked as active.</summary>
    public int ActivePlansCount { get; set; }

    /// <summary>Total number of registered customers.</summary>
    public int CustomersCount { get; set; }

    /// <summary>Total number of service orders.</summary>
    public int OrdersCount { get; set; }

    /// <summary>Total number of connection details (activated connections).</summary>
    public int ConnectionsCount { get; set; }

    /// <summary>Total number of equipment inventory records.</summary>
    public int EquipmentCount { get; set; }

    /// <summary>Total number of bills generated.</summary>
    public int BillsCount { get; set; }

    /// <summary>Total number of customer payments recorded.</summary>
    public int PaymentsCount { get; set; }

    /// <summary>Sum of TotalPayable across every generated bill.</summary>
    public decimal TotalBilled { get; set; }

    /// <summary>Sum of AmountPaid across every recorded payment.</summary>
    public decimal TotalCollected { get; set; }

    /// <summary>Sum of TotalPayable for bills that are not yet Paid.</summary>
    public decimal OutstandingBalance { get; set; }

    /// <summary>Number of bills settled in full.</summary>
    public int PaidBillsCount { get; set; }

    /// <summary>Number of unpaid bills that are not yet past their due date.</summary>
    public int UnpaidBillsCount { get; set; }

    /// <summary>Number of unpaid bills past their due date.</summary>
    public int OverdueBillsCount { get; set; }

    /// <summary>Total number of customer feedback tickets.</summary>
    public int FeedbackCount { get; set; }

    /// <summary>Total number of vendor records.</summary>
    public int VendorsCount { get; set; }

    /// <summary>Total number of seeded employee/user accounts.</summary>
    public int EmployeesCount { get; set; }

    /// <summary>Total units currently held in equipment inventory.</summary>
    public int EquipmentUnitsInStock { get; set; }
}
