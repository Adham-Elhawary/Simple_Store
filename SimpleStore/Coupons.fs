namespace SimpleStore

open System

/// Coupon management operations
module Coupons =
    
    /// Validate a coupon code
    let validate (code: string) : Coupon option =
        match Database.getCouponByCode code with
        | Some coupon ->
            let isActive = coupon.IsActive
            let notExpired = 
                match coupon.ExpiryDate with
                | Some expiry -> DateTime.Now < expiry
                | None -> true
            if isActive && notExpired then Some coupon
            else None
        | None -> None
    
    /// Check if coupon code exists
    let exists (code: string) : bool =
        Database.getCouponByCode code |> Option.isSome
    
    /// Get discount percentage for a valid coupon
    let getDiscount (code: string) : decimal option =
        validate code |> Option.map (fun c -> c.DiscountPercent)
    
    /// Create a new coupon (admin only)
    let create (code: string) (discount: decimal) (expiryDate: DateTime option) : OperationResult<Coupon> =
        if String.IsNullOrWhiteSpace(code) then
            Failure "Coupon code cannot be empty"
        elif discount <= 0m || discount > 100m then
            Failure "Discount must be between 1 and 100 percent"
        elif exists code then
            Failure "Coupon code already exists"
        else
            let coupon = {
                Id = 0
                Code = code.ToUpper()
                DiscountPercent = discount
                ExpiryDate = expiryDate
                IsActive = true
            }
            Database.addCoupon coupon
    
    /// Deactivate a coupon
    let deactivate (couponId: int) : bool =
        Database.deleteCoupon couponId
    
    /// Get all active coupons
    let getAllActive () : Coupon list =
        Database.getAllCoupons()
        |> List.filter (fun c -> 
            c.IsActive && 
            match c.ExpiryDate with
            | Some expiry -> DateTime.Now < expiry
            | None -> true)
