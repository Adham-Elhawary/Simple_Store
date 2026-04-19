namespace SimpleStore

/// Sales analytics for admin dashboard
module Analytics =
    
    /// Get total revenue from all orders
    let getTotalRevenue () : decimal =
        Database.getAllOrders()
        |> List.sumBy (fun o -> o.Total)
    
    /// Get order count
    let getOrderCount () : int =
        Database.getAllOrders() |> List.length
    
    /// Get user count
    let getUserCount () : int =
        Database.getAllUsers() |> List.length
    
    /// Get product count
    let getProductCount () : int =
        Database.getAllProducts() |> List.length
    
    /// Get active coupon count
    let getActiveCouponCount () : int =
        Coupons.getAllActive() |> List.length
    
    /// Get revenue by date (simplified - groups by date)
    let getRevenueByDate () : (string * decimal) list =
        Database.getAllOrders()
        |> List.groupBy (fun o -> o.Timestamp.Date.ToShortDateString())
        |> List.map (fun (date, orders) -> (date, orders |> List.sumBy (fun o -> o.Total)))
        |> List.sortByDescending fst
        |> List.truncate 10
    
    /// Get dashboard summary
    type DashboardSummary = {
        TotalRevenue: decimal
        OrderCount: int
        UserCount: int
        ProductCount: int
        ActiveCouponCount: int
    }
    
    let getDashboardSummary () : DashboardSummary =
        {
            TotalRevenue = getTotalRevenue()
            OrderCount = getOrderCount()
            UserCount = getUserCount()
            ProductCount = getProductCount()
            ActiveCouponCount = getActiveCouponCount()
        }
