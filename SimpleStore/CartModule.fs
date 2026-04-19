namespace SimpleStore

/// Immutable cart operations using pure functions
module CartModule =
    
    /// Create an empty cart for a user
    let empty (userId: int) : Cart =
        { UserId = userId; Items = [] }
    
    /// Add an item to the cart (returns new cart)
    let addItem (cart: Cart) (productId: int) (quantity: int) : Cart =
        match cart.Items |> List.tryFind (fun i -> i.ProductId = productId) with
        | Some existing ->
            // Update quantity of existing item
            let updatedItems = 
                cart.Items 
                |> List.map (fun item -> 
                    if item.ProductId = productId then
                        { item with Quantity = item.Quantity + quantity }
                    else item)
            { cart with Items = updatedItems }
        | None ->
            // Add new item
            let newItem = { ProductId = productId; Quantity = quantity }
            { cart with Items = newItem :: cart.Items }
    
    /// Remove an item from the cart (returns new cart)
    let removeItem (cart: Cart) (productId: int) : Cart =
        { cart with Items = cart.Items |> List.filter (fun i -> i.ProductId <> productId) }
    
    /// Update quantity of an item (returns new cart)
    let updateQuantity (cart: Cart) (productId: int) (newQuantity: int) : Cart =
        if newQuantity <= 0 then
            removeItem cart productId
        else
            let updatedItems = 
                cart.Items 
                |> List.map (fun item -> 
                    if item.ProductId = productId then
                        { item with Quantity = newQuantity }
                    else item)
            { cart with Items = updatedItems }
    
    /// Clear all items from cart (returns new cart)
    let clear (cart: Cart) : Cart =
        { cart with Items = [] }
    
    /// Get item count in cart
    let itemCount (cart: Cart) : int =
        cart.Items |> List.sumBy (fun i -> i.Quantity)
    
    /// Check if cart is empty
    let isEmpty (cart: Cart) : bool =
        List.isEmpty cart.Items
    
    /// Check if product is in cart
    let contains (cart: Cart) (productId: int) : bool =
        cart.Items |> List.exists (fun i -> i.ProductId = productId)
    
    /// Get quantity of a specific item
    let getQuantity (cart: Cart) (productId: int) : int =
        cart.Items 
        |> List.tryFind (fun i -> i.ProductId = productId)
        |> Option.map (fun i -> i.Quantity)
        |> Option.defaultValue 0
