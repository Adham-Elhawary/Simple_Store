namespace SimpleStore

/// Price calculation functions
module Pricing =
    
    /// Calculate subtotal for cart items
    let calculateSubtotal (catalog: Map<int, Product>) (items: CartItem list) : decimal =
        items
        |> List.sumBy (fun item ->
            match Map.tryFind item.ProductId catalog with
            | Some product -> product.Price * decimal item.Quantity
            | None -> 0m)
    
    /// Apply discount percentage to a total
    let applyDiscount (total: decimal) (discountPercent: decimal) : decimal =
        let discount = total * (discountPercent / 100m)
        total - discount
    
    /// Calculate total with coupon
    let calculateTotal (catalog: Map<int, Product>) (cart: Cart) (couponCode: string option) : decimal * decimal =
        let subtotal = calculateSubtotal catalog cart.Items
        match couponCode with
        | Some code ->
            match Coupons.validate code with
            | Some coupon ->
                let discount = subtotal * (coupon.DiscountPercent / 100m)
                (subtotal, subtotal - discount)
            | None -> (subtotal, subtotal)
        | None -> (subtotal, subtotal)
    
    /// Get discount amount
    let getDiscountAmount (subtotal: decimal) (couponCode: string option) : decimal =
        match couponCode with
        | Some code ->
            match Coupons.validate code with
            | Some coupon -> subtotal * (coupon.DiscountPercent / 100m)
            | None -> 0m
        | None -> 0m
    
    /// Format price for display
    let formatPrice (price: decimal) : string =
        sprintf "$%.2f" price
