namespace SimpleStore

open System
open Avalonia
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Hosts
open Avalonia.Layout
open Avalonia.Media
open SimpleStore.Views

/// Main application shell with stateful navigation
module Shell =
    
    type Screen =
        | Login
        | Admin of User
        | Store of User
    
    // Helper to create stat card for analytics
    let private statCard title value =
        Border.create [
            Border.margin 8.0
            Border.padding 24.0
            Border.cornerRadius 12.0
            Border.background Theme.bgCardBrush
            Border.width 180.0
            Border.child (
                StackPanel.create [
                    StackPanel.children [
                        TextBlock.create [
                            TextBlock.text title
                            TextBlock.foreground Theme.textMutedBrush
                        ]
                        TextBlock.create [
                            TextBlock.text value
                            TextBlock.fontSize 28.0
                            TextBlock.fontWeight FontWeight.Bold
                            TextBlock.foreground Theme.accentSuccessBrush
                        ]
                    ]
                ]
            )
        ]
    
    // Helper for list item rows
    let private listItemRow (cols: string) (children: Types.IView list) =
        Border.create [
            Border.padding 16.0
            Border.cornerRadius 8.0
            Border.background Theme.bgCardBrush
            Border.margin (0.0, 4.0, 0.0, 0.0)
            Border.child (
                Grid.create [
                    Grid.columnDefinitions cols
                    Grid.children children
                ]
            )
        ]
    
    let view () =
        Component(fun ctx ->
            // Login state
            let screen = ctx.useState Login
            let username = ctx.useState ""
            let password = ctx.useState ""
            let isRegistering = ctx.useState false
            let errorMessage = ctx.useState ""
            
            // Store state
            let products = ctx.useState (Database.getAllProducts() |> Search.inStockOnly)
            let cart = ctx.useState<Cart option> None
            let couponCode = ctx.useState ""
            let searchTerm = ctx.useState ""
            let selectedCategory = ctx.useState "All"
            let statusMessage = ctx.useState ""
            let showOrderHistory = ctx.useState false
            let showWishlist = ctx.useState false
            let orders = ctx.useState<Order list> []
            let wishlist = ctx.useState<int list> []
            let selectedOrder = ctx.useState<Order option> None
            
            // Admin state
            let activeTab = ctx.useState "Analytics"
            let adminProducts = ctx.useState (Database.getAllProducts())
            let coupons = ctx.useState (Database.getAllCoupons())
            let users = ctx.useState (Database.getAllUsers())
            let allOrders = ctx.useState (Database.getAllOrders())
            let adminStatus = ctx.useState ""
            let newProductName = ctx.useState ""
            let newProductPrice = ctx.useState ""
            let newProductStock = ctx.useState ""
            let newProductCategory = ctx.useState "Other"
            let newCouponCode = ctx.useState ""
            let newCouponDiscount = ctx.useState ""
            
            match screen.Current with
            | Login ->
                let handleLogin () =
                    if String.IsNullOrWhiteSpace(username.Current) then
                        errorMessage.Set "Please enter username"
                    elif String.IsNullOrWhiteSpace(password.Current) then
                        errorMessage.Set "Please enter password"
                    elif isRegistering.Current then
                        match Auth.register username.Current password.Current with
                        | Success user ->
                            if Auth.isAdmin user then
                                screen.Set (Admin user)
                            else
                                cart.Set (Some (CartModule.empty user.Id))
                                wishlist.Set (Database.getWishlist user.Id)
                                screen.Set (Store user)
                        | Failure msg -> errorMessage.Set msg
                    else
                        match Auth.login username.Current password.Current with
                        | Some user ->
                            if Auth.isAdmin user then
                                screen.Set (Admin user)
                            else
                                cart.Set (Some (CartModule.empty user.Id))
                                wishlist.Set (Database.getWishlist user.Id)
                                screen.Set (Store user)
                        | None -> errorMessage.Set "Invalid username or password"
                
                // Login UI
                Grid.create [
                    Grid.background Theme.bgPrimaryBrush
                    Grid.children [
                        Border.create [
                            Border.horizontalAlignment HorizontalAlignment.Center
                            Border.verticalAlignment VerticalAlignment.Center
                            Border.width 400.0
                            Border.background Theme.bgCardBrush
                            Border.cornerRadius 16.0
                            Border.padding 32.0
                            Border.child (
                                StackPanel.create [
                                    StackPanel.spacing 20.0
                                    StackPanel.children [
                                        TextBlock.create [
                                            TextBlock.text "🛒"
                                            TextBlock.fontSize 64.0
                                            TextBlock.horizontalAlignment HorizontalAlignment.Center
                                        ]
                                        TextBlock.create [
                                            TextBlock.text "Simple Store"
                                            TextBlock.fontSize 32.0
                                            TextBlock.fontWeight FontWeight.Bold
                                            TextBlock.foreground Theme.textPrimaryBrush
                                            TextBlock.horizontalAlignment HorizontalAlignment.Center
                                        ]
                                        TextBlock.create [
                                            TextBlock.text (if isRegistering.Current then "Create an account" else "Welcome back!")
                                            TextBlock.fontSize 16.0
                                            TextBlock.foreground Theme.textMutedBrush
                                            TextBlock.horizontalAlignment HorizontalAlignment.Center
                                            TextBlock.margin (0.0, 0.0, 0.0, 16.0)
                                        ]
                                        StackPanel.create [
                                            StackPanel.spacing 6.0
                                            StackPanel.children [
                                                Components.label "Username"
                                                Components.styledInput "Enter username" username.Current (fun t -> 
                                                    username.Set t
                                                    errorMessage.Set "")
                                            ]
                                        ]
                                        StackPanel.create [
                                            StackPanel.spacing 6.0
                                            StackPanel.children [
                                                Components.label "Password"
                                                Components.passwordInput "Enter password" password.Current (fun t -> 
                                                    password.Set t
                                                    errorMessage.Set "")
                                            ]
                                        ]
                                        if not (String.IsNullOrEmpty(errorMessage.Current)) then
                                            Components.errorText errorMessage.Current
                                        Components.styledButton (if isRegistering.Current then "Create Account" else "Sign In") true handleLogin
                                        Button.create [
                                            Button.content (if isRegistering.Current then "Already have an account? Sign in" else "Don't have an account? Register")
                                            Button.background (SolidColorBrush(Colors.Transparent))
                                            Button.foreground Theme.textMutedBrush
                                            Button.horizontalAlignment HorizontalAlignment.Center
                                            Button.onClick (fun _ -> isRegistering.Set (not isRegistering.Current))
                                        ]
                                    ]
                                ]
                            )
                        ]
                    ]
                ]
            
            | Admin user ->
                let handleLogout () =
                    username.Set ""
                    password.Set ""
                    errorMessage.Set ""
                    screen.Set Login
                
                let refreshData () =
                    adminProducts.Set (Database.getAllProducts())
                    coupons.Set (Database.getAllCoupons())
                    users.Set (Database.getAllUsers())
                    allOrders.Set (Database.getAllOrders())
                
                let addProduct () =
                    match Decimal.TryParse(newProductPrice.Current), Int32.TryParse(newProductStock.Current) with
                    | (true, price), (true, stock) when not (String.IsNullOrWhiteSpace(newProductName.Current)) ->
                        let product = {
                            Id = 0
                            Name = newProductName.Current
                            Description = ""
                            Price = price
                            Category = Category.fromString newProductCategory.Current
                            Stock = stock
                            ImagePath = None
                        }
                        match Database.addProduct product with
                        | Success _ ->
                            refreshData()
                            newProductName.Set ""
                            newProductPrice.Set ""
                            newProductStock.Set ""
                            adminStatus.Set "Product added!"
                        | Failure e -> adminStatus.Set e
                    | _ -> adminStatus.Set "Invalid input"
                
                let deleteProduct id =
                    Database.deleteProduct id |> ignore
                    refreshData()
                    adminStatus.Set "Deleted"
                
                let addCoupon () =
                    match Decimal.TryParse(newCouponDiscount.Current) with
                    | true, discount when not (String.IsNullOrWhiteSpace(newCouponCode.Current)) ->
                        match Coupons.create newCouponCode.Current discount None with
                        | Success _ ->
                            refreshData()
                            newCouponCode.Set ""
                            newCouponDiscount.Set ""
                            adminStatus.Set "Coupon created!"
                        | Failure e -> adminStatus.Set e
                    | _ -> adminStatus.Set "Invalid input"
                
                let deleteCoupon id =
                    Coupons.deactivate id |> ignore
                    refreshData()
                
                let deleteUser id =
                    if id <> user.Id then
                        Database.deleteUser id |> ignore
                        refreshData()
                
                // Admin UI
                Grid.create [
                    Grid.columnDefinitions "250, *"
                    Grid.background Theme.bgPrimaryBrush
                    Grid.children [
                        // Sidebar
                        Border.create [
                            Grid.column 0
                            Border.background Theme.bgCardBrush
                            Border.padding 16.0
                            Border.child (
                                DockPanel.create [
                                    DockPanel.children [
                                        StackPanel.create [
                                            DockPanel.dock Dock.Top
                                            StackPanel.margin (0.0, 0.0, 0.0, 24.0)
                                            StackPanel.children [
                                                TextBlock.create [
                                                    TextBlock.text "🛒 Simple Store"
                                                    TextBlock.fontSize 20.0
                                                    TextBlock.fontWeight FontWeight.Bold
                                                    TextBlock.foreground Theme.textPrimaryBrush
                                                ]
                                                TextBlock.create [
                                                    TextBlock.text "Admin Dashboard"
                                                    TextBlock.foreground Theme.textMutedBrush
                                                ]
                                                TextBlock.create [
                                                    TextBlock.text (sprintf "Hello, %s" user.Username)
                                                    TextBlock.foreground Theme.textSecondaryBrush
                                                    TextBlock.margin (0.0, 16.0, 0.0, 0.0)
                                                ]
                                            ]
                                        ]
                                        Button.create [
                                            DockPanel.dock Dock.Bottom
                                            Button.content "🚪 Logout"
                                            Button.padding (16.0, 12.0)
                                            Button.cornerRadius 8.0
                                            Button.background Theme.accentDangerBrush
                                            Button.foreground Theme.textPrimaryBrush
                                            Button.horizontalAlignment HorizontalAlignment.Stretch
                                            Button.onClick (fun _ -> handleLogout())
                                        ]
                                        StackPanel.create [
                                            StackPanel.spacing 4.0
                                            StackPanel.children [
                                                Components.menuButton "📊" "Analytics" (activeTab.Current = "Analytics") (fun () -> activeTab.Set "Analytics")
                                                Components.menuButton "📦" "Products" (activeTab.Current = "Products") (fun () -> activeTab.Set "Products")
                                                Components.menuButton "🎫" "Coupons" (activeTab.Current = "Coupons") (fun () -> activeTab.Set "Coupons")
                                                Components.menuButton "👥" "Users" (activeTab.Current = "Users") (fun () -> activeTab.Set "Users")
                                                Components.menuButton "📋" "Orders" (activeTab.Current = "Orders") (fun () -> activeTab.Set "Orders")
                                            ]
                                        ]
                                    ]
                                ]
                            )
                        ]
                        
                        // Main content
                        ScrollViewer.create [
                            Grid.column 1
                            ScrollViewer.padding 24.0
                            ScrollViewer.content (
                                StackPanel.create [
                                    StackPanel.spacing 16.0
                                    StackPanel.children [
                                        if not (String.IsNullOrEmpty(adminStatus.Current)) then
                                            Border.create [
                                                Border.padding (16.0, 12.0)
                                                Border.cornerRadius 8.0
                                                Border.background Theme.bgSecondaryBrush
                                                Border.child (Components.successText adminStatus.Current)
                                            ]
                                        
                                        match activeTab.Current with
                                        | "Analytics" ->
                                            let summary = Analytics.getDashboardSummary()
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Components.heading "📊 Analytics Dashboard"
                                                    WrapPanel.create [
                                                        WrapPanel.children [
                                                            statCard "Revenue" (Pricing.formatPrice summary.TotalRevenue)
                                                            statCard "Orders" (string summary.OrderCount)
                                                            statCard "Users" (string summary.UserCount)
                                                            statCard "Products" (string summary.ProductCount)
                                                        ]
                                                    ]
                                                ]
                                            ]
                                        
                                        | "Products" ->
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Components.heading "📦 Products"
                                                    Components.card [
                                                        Components.styledInput "Product Name" newProductName.Current (fun t -> newProductName.Set t)
                                                        Grid.create [
                                                            Grid.columnDefinitions "*, *, *"
                                                            Grid.children [
                                                                TextBox.create [
                                                                    Grid.column 0
                                                                    TextBox.watermark "Price"
                                                                    TextBox.text newProductPrice.Current
                                                                    TextBox.margin (0.0, 0.0, 8.0, 0.0)
                                                                    TextBox.onTextChanged (fun t -> newProductPrice.Set t)
                                                                ]
                                                                TextBox.create [
                                                                    Grid.column 1
                                                                    TextBox.watermark "Stock"
                                                                    TextBox.text newProductStock.Current
                                                                    TextBox.margin (0.0, 0.0, 8.0, 0.0)
                                                                    TextBox.onTextChanged (fun t -> newProductStock.Set t)
                                                                ]
                                                                ComboBox.create [
                                                                    Grid.column 2
                                                                    ComboBox.dataItems ["Electronics"; "Clothing"; "Food"; "Books"; "Other"]
                                                                    ComboBox.selectedItem newProductCategory.Current
                                                                    ComboBox.onSelectedItemChanged (fun i ->
                                                                        match i with
                                                                        | :? string as s -> newProductCategory.Set s
                                                                        | _ -> ())
                                                                ]
                                                            ]
                                                        ]
                                                        Components.styledButton "➕ Add Product" true addProduct
                                                    ]
                                                    for p in adminProducts.Current do
                                                        listItemRow "*, Auto, Auto, Auto" [
                                                            TextBlock.create [
                                                                Grid.column 0
                                                                TextBlock.text p.Name
                                                                TextBlock.foreground Theme.textPrimaryBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 1
                                                                TextBlock.text (Pricing.formatPrice p.Price)
                                                                TextBlock.foreground Theme.accentSuccessBrush
                                                                TextBlock.margin (16.0, 0.0)
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 2
                                                                TextBlock.text (sprintf "Stock: %d" p.Stock)
                                                                TextBlock.foreground Theme.textMutedBrush
                                                                TextBlock.margin (16.0, 0.0)
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            Button.create [
                                                                Grid.column 3
                                                                Button.content "🗑️"
                                                                Button.background Theme.accentDangerBrush
                                                                Button.foreground Theme.textPrimaryBrush
                                                                Button.onClick (fun _ -> deleteProduct p.Id)
                                                            ]
                                                        ]
                                                ]
                                            ]
                                        
                                        | "Coupons" ->
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Components.heading "🎫 Coupons"
                                                    Components.card [
                                                        Components.styledInput "Coupon Code" newCouponCode.Current (fun t -> newCouponCode.Set t)
                                                        Components.styledInput "Discount %" newCouponDiscount.Current (fun t -> newCouponDiscount.Set t)
                                                        Components.styledButton "➕ Create Coupon" true addCoupon
                                                    ]
                                                    for c in coupons.Current do
                                                        listItemRow "*, Auto, Auto" [
                                                            TextBlock.create [
                                                                Grid.column 0
                                                                TextBlock.text (sprintf "%s (%.0f%% off)" c.Code c.DiscountPercent)
                                                                TextBlock.foreground Theme.textPrimaryBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 1
                                                                TextBlock.text (if c.IsActive then "Active" else "Inactive")
                                                                TextBlock.foreground (if c.IsActive then Theme.accentSuccessBrush else Theme.textMutedBrush)
                                                                TextBlock.margin (16.0, 0.0)
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            Button.create [
                                                                Grid.column 2
                                                                Button.content "🗑️"
                                                                Button.background Theme.accentDangerBrush
                                                                Button.foreground Theme.textPrimaryBrush
                                                                Button.onClick (fun _ -> deleteCoupon c.Id)
                                                            ]
                                                        ]
                                                ]
                                            ]
                                        
                                        | "Users" ->
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Components.heading "👥 Users"
                                                    for u in users.Current do
                                                        listItemRow "*, Auto, Auto" [
                                                            TextBlock.create [
                                                                Grid.column 0
                                                                TextBlock.text u.Username
                                                                TextBlock.foreground Theme.textPrimaryBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 1
                                                                TextBlock.text (Role.toString u.Role)
                                                                TextBlock.foreground Theme.textMutedBrush
                                                                TextBlock.margin (16.0, 0.0)
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            if u.Id <> user.Id then
                                                                Button.create [
                                                                    Grid.column 2
                                                                    Button.content "🗑️"
                                                                    Button.background Theme.accentDangerBrush
                                                                    Button.foreground Theme.textPrimaryBrush
                                                                    Button.onClick (fun _ -> deleteUser u.Id)
                                                                ]
                                                        ]
                                                ]
                                            ]
                                        
                                        | _ -> // Orders
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Components.heading "📋 Orders"
                                                    for o in allOrders.Current do
                                                        listItemRow "Auto, *, Auto, Auto" [
                                                            TextBlock.create [
                                                                Grid.column 0
                                                                TextBlock.text (sprintf "#%d" o.Id)
                                                                TextBlock.fontWeight FontWeight.Bold
                                                                TextBlock.foreground Theme.textPrimaryBrush
                                                                TextBlock.margin (0.0, 0.0, 16.0, 0.0)
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 1
                                                                TextBlock.text (sprintf "User #%d" o.UserId)
                                                                TextBlock.foreground Theme.textSecondaryBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 2
                                                                TextBlock.text (Pricing.formatPrice o.Total)
                                                                TextBlock.foreground Theme.accentSuccessBrush
                                                                TextBlock.margin (16.0, 0.0)
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 3
                                                                TextBlock.text (o.Timestamp.ToShortDateString())
                                                                TextBlock.foreground Theme.textMutedBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                            ]
                                                        ]
                                                ]
                                            ]
                                    ]
                                ]
                            )
                        ]
                    ]
                ]
            
            | Store user ->
                let handleLogout () =
                    username.Set ""
                    password.Set ""
                    errorMessage.Set ""
                    cart.Set None
                    screen.Set Login
                
                // Helper to get current cart - called inside closures to get fresh value
                let getCurrentCart () = 
                    match cart.Current with 
                    | Some c -> c 
                    | None -> CartModule.empty user.Id
                
                // For display only - computed values for UI
                let displayCart = getCurrentCart()
                let catalog = Catalog.loadCatalog()
                let displayCode = if String.IsNullOrWhiteSpace(couponCode.Current) then None else Some couponCode.Current
                let (displaySubtotal, displayTotal) = Pricing.calculateTotal catalog displayCart displayCode
                let displayDiscount = displaySubtotal - displayTotal
                
                let addToCart productId =
                    // Read FRESH cart value inside closure
                    let freshCart = getCurrentCart()
                    match Database.getProductById productId with
                    | Some p when p.Stock > 0 ->
                        let newCart = CartModule.addItem freshCart productId 1
                        cart.Set (Some newCart)
                        statusMessage.Set (sprintf "Added '%s' to cart" p.Name)
                    | Some _ -> statusMessage.Set "Item out of stock"
                    | None -> statusMessage.Set "Product not found"
                
                let updateQty productId qty =
                    // Read FRESH cart value inside closure
                    let freshCart = getCurrentCart()
                    if qty <= 0 then
                        cart.Set (Some (CartModule.removeItem freshCart productId))
                        statusMessage.Set "Item removed"
                    else
                        cart.Set (Some (CartModule.updateQuantity freshCart productId qty))
                
                let clearCartFn () =
                    cart.Set (Some (CartModule.empty user.Id))
                    statusMessage.Set "Cart cleared"
                
                let doSearch () =
                    let all = Database.getAllProducts() |> Search.inStockOnly
                    let withName =
                        if String.IsNullOrWhiteSpace(searchTerm.Current) then all
                        else Search.byName all searchTerm.Current
                    let filtered =
                        if selectedCategory.Current = "All" then withName
                        else Search.byCategory withName (Category.fromString selectedCategory.Current)
                    products.Set filtered
                
                let checkout () =
                    // Read FRESH cart value inside closure
                    let freshCart = getCurrentCart()
                    let freshCatalog = Catalog.loadCatalog()
                    let freshCode = if String.IsNullOrWhiteSpace(couponCode.Current) then None else Some couponCode.Current
                    let (_, freshTotal) = Pricing.calculateTotal freshCatalog freshCart freshCode
                    
                    if CartModule.isEmpty freshCart then
                        statusMessage.Set "Your cart is empty!"
                    else
                        let order = {
                            Id = 0
                            UserId = user.Id
                            Items = freshCart.Items
                            Total = freshTotal
                            CouponCode = freshCode
                            Timestamp = DateTime.Now
                        }
                        match Database.saveOrder order with
                        | Success o ->
                            // Update stock for each item
                            for item in freshCart.Items do
                                match Catalog.getProduct freshCatalog item.ProductId with
                                | Some p -> Database.updateStock p.Id (p.Stock - item.Quantity) |> ignore
                                | None -> ()
                            // Auto-save order summary as JSON
                            let _ = JsonOperations.saveOrderSummary o freshCatalog user.Username
                            // Clear cart and refresh
                            cart.Set (Some (CartModule.empty user.Id))
                            couponCode.Set ""
                            products.Set (Database.getAllProducts() |> Search.inStockOnly)
                            // Refresh orders so user can see the new order
                            orders.Set (Database.getOrdersByUser user.Id)
                            statusMessage.Set (sprintf "✅ Order #%d placed! Total: %s - JSON saved to 'orders' folder" o.Id (Pricing.formatPrice freshTotal))
                        | Failure e -> statusMessage.Set (sprintf "❌ Checkout failed: %s" e)
                
                // Wishlist functions
                let loadWishlistData () =
                    wishlist.Set (Database.getWishlist user.Id)
                
                let toggleWishlist productId =
                    let currentWishlist = wishlist.Current
                    if List.contains productId currentWishlist then
                        Database.removeFromWishlist user.Id productId |> ignore
                        wishlist.Set (List.filter (fun id -> id <> productId) currentWishlist)
                        statusMessage.Set "Removed from wishlist"
                    else
                        Database.addToWishlist user.Id productId |> ignore
                        wishlist.Set (productId :: currentWishlist)
                        statusMessage.Set "Added to wishlist ❤️"
                
                let isInWishlist productId = List.contains productId wishlist.Current
                
                let addFromWishlistToCart productId =
                    addToCart productId
                    Database.removeFromWishlist user.Id productId |> ignore
                    wishlist.Set (List.filter (fun id -> id <> productId) wishlist.Current)
                
                // Store UI
                Grid.create [
                    Grid.columnDefinitions "*, 350"
                    Grid.background Theme.bgPrimaryBrush
                    Grid.children [
                        // Main area
                        Grid.create [
                            Grid.column 0
                            Grid.rowDefinitions "Auto, Auto, *"
                            Grid.margin 20.0
                            Grid.children [
                                // Header
                                Grid.create [
                                    Grid.row 0
                                    Grid.columnDefinitions "*, Auto"
                                    Grid.margin (0.0, 0.0, 0.0, 16.0)
                                    Grid.children [
                                        StackPanel.create [
                                            Grid.column 0
                                            StackPanel.children [
                                                TextBlock.create [
                                                    TextBlock.text "🛒 Simple Store"
                                                    TextBlock.fontSize 28.0
                                                    TextBlock.fontWeight FontWeight.Bold
                                                    TextBlock.foreground Theme.textPrimaryBrush
                                                ]
                                                TextBlock.create [
                                                    TextBlock.text (sprintf "Welcome, %s!" user.Username)
                                                    TextBlock.foreground Theme.textMutedBrush
                                                ]
                                            ]
                                        ]
                                        Button.create [
                                            Grid.column 1
                                            Button.content "🚪 Logout"
                                            Button.padding (16.0, 10.0)
                                            Button.cornerRadius 8.0
                                            Button.background Theme.accentDangerBrush
                                            Button.foreground Theme.textPrimaryBrush
                                            Button.onClick (fun _ -> handleLogout())
                                        ]
                                    ]
                                ]
                                
                                // Status
                                if not (String.IsNullOrEmpty(statusMessage.Current)) then
                                    Border.create [
                                        Grid.row 1
                                        Border.padding (16.0, 12.0)
                                        Border.cornerRadius 8.0
                                        Border.background Theme.bgCardBrush
                                        Border.margin (0.0, 0.0, 0.0, 16.0)
                                        Border.child (Components.successText statusMessage.Current)
                                    ]
                                
                                // Content
                                if showOrderHistory.Current then
                                    ScrollViewer.create [
                                        Grid.row 2
                                        ScrollViewer.content (
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Button.create [
                                                        Button.content "← Back to Store"
                                                        Button.background Theme.bgSecondaryBrush
                                                        Button.foreground Theme.textSecondaryBrush
                                                        Button.padding (16.0, 10.0)
                                                        Button.cornerRadius 8.0
                                                        Button.onClick (fun _ -> 
                                                            showOrderHistory.Set false
                                                            selectedOrder.Set None)
                                                    ]
                                                    Components.heading "📋 Your Order History"
                                                    
                                                    if List.isEmpty orders.Current then
                                                        Border.create [
                                                            Border.padding 32.0
                                                            Border.background Theme.bgCardBrush
                                                            Border.cornerRadius 12.0
                                                            Border.child (
                                                                TextBlock.create [
                                                                    TextBlock.text "No orders yet. Start shopping!"
                                                                    TextBlock.foreground Theme.textMutedBrush
                                                                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                                                                ]
                                                            )
                                                        ]
                                                    else
                                                        for o in orders.Current do
                                                            Border.create [
                                                                Border.padding 20.0
                                                                Border.cornerRadius 12.0
                                                                Border.background Theme.bgCardBrush
                                                                Border.margin (0.0, 8.0, 0.0, 0.0)
                                                                Border.child (
                                                                    StackPanel.create [
                                                                        StackPanel.spacing 12.0
                                                                        StackPanel.children [
                                                                            // Order header
                                                                            Grid.create [
                                                                                Grid.columnDefinitions "Auto, *, Auto"
                                                                                Grid.children [
                                                                                    TextBlock.create [
                                                                                        Grid.column 0
                                                                                        TextBlock.text (sprintf "🧾 Order #%d" o.Id)
                                                                                        TextBlock.fontSize 18.0
                                                                                        TextBlock.fontWeight FontWeight.Bold
                                                                                        TextBlock.foreground Theme.textPrimaryBrush
                                                                                    ]
                                                                                    TextBlock.create [
                                                                                        Grid.column 1
                                                                                        TextBlock.text (o.Timestamp.ToString("MMMM dd, yyyy 'at' hh:mm tt"))
                                                                                        TextBlock.foreground Theme.textMutedBrush
                                                                                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                                                                                        TextBlock.verticalAlignment VerticalAlignment.Center
                                                                                    ]
                                                                                    TextBlock.create [
                                                                                        Grid.column 2
                                                                                        TextBlock.text (Pricing.formatPrice o.Total)
                                                                                        TextBlock.fontSize 20.0
                                                                                        TextBlock.fontWeight FontWeight.Bold
                                                                                        TextBlock.foreground Theme.accentSuccessBrush
                                                                                    ]
                                                                                ]
                                                                            ]
                                                                            
                                                                            // Divider
                                                                            Border.create [
                                                                                Border.height 1.0
                                                                                Border.background (SolidColorBrush(Color.Parse("#374151")))
                                                                            ]
                                                                            
                                                                            // Order items
                                                                            TextBlock.create [
                                                                                TextBlock.text "Items Ordered:"
                                                                                TextBlock.fontWeight FontWeight.SemiBold
                                                                                TextBlock.foreground Theme.textSecondaryBrush
                                                                            ]
                                                                            
                                                                            for item in o.Items do
                                                                                match Database.getProductById item.ProductId with
                                                                                | Some p ->
                                                                                    Grid.create [
                                                                                        Grid.columnDefinitions "*, Auto, Auto"
                                                                                        Grid.margin (0.0, 4.0, 0.0, 0.0)
                                                                                        Grid.children [
                                                                                            TextBlock.create [
                                                                                                Grid.column 0
                                                                                                TextBlock.text p.Name
                                                                                                TextBlock.foreground Theme.textPrimaryBrush
                                                                                            ]
                                                                                            TextBlock.create [
                                                                                                Grid.column 1
                                                                                                TextBlock.text (sprintf "x%d" item.Quantity)
                                                                                                TextBlock.foreground Theme.textMutedBrush
                                                                                                TextBlock.margin (16.0, 0.0)
                                                                                            ]
                                                                                            TextBlock.create [
                                                                                                Grid.column 2
                                                                                                TextBlock.text (Pricing.formatPrice (p.Price * decimal item.Quantity))
                                                                                                TextBlock.foreground Theme.textSecondaryBrush
                                                                                            ]
                                                                                        ]
                                                                                    ]
                                                                                | None ->
                                                                                    TextBlock.create [
                                                                                        TextBlock.text (sprintf "Product #%d (x%d)" item.ProductId item.Quantity)
                                                                                        TextBlock.foreground Theme.textMutedBrush
                                                                                    ]
                                                                            
                                                                            // Coupon info if applied
                                                                            match o.CouponCode with
                                                                            | Some code ->
                                                                                Border.create [
                                                                                    Border.margin (0.0, 8.0, 0.0, 0.0)
                                                                                    Border.padding (12.0, 8.0)
                                                                                    Border.cornerRadius 8.0
                                                                                    Border.background Theme.bgSecondaryBrush
                                                                                    Border.child (
                                                                                        TextBlock.create [
                                                                                            TextBlock.text (sprintf "🎟️ Coupon Applied: %s" code)
                                                                                            TextBlock.foreground Theme.accentSuccessBrush
                                                                                        ]
                                                                                    )
                                                                                ]
                                                                            | None -> ()
                                                                            
                                                                            // Save as JSON button
                                                                            Button.create [
                                                                                Button.content "💾 Save as JSON"
                                                                                Button.margin (0.0, 12.0, 0.0, 0.0)
                                                                                Button.padding (16.0, 8.0)
                                                                                Button.cornerRadius 8.0
                                                                                Button.background Theme.accentPrimaryBrush
                                                                                Button.foreground Theme.textPrimaryBrush
                                                                                Button.tag (box o)  // Store order in tag
                                                                                Button.onClick (fun e ->
                                                                                    let btn = e.Source :?> Button
                                                                                    let order = btn.Tag :?> Order
                                                                                    match JsonOperations.saveOrderSummary order catalog user.Username with
                                                                                    | Success path ->
                                                                                        statusMessage.Set (sprintf "✅ Order saved to: %s" (System.IO.Path.GetFileName(path)))
                                                                                    | Failure msg ->
                                                                                        statusMessage.Set (sprintf "❌ Failed to save: %s" msg))
                                                                            ]
                                                                        ]
                                                                    ]
                                                                )
                                                            ]
                                                ]
                                            ]
                                        )
                                    ]
                                elif showWishlist.Current then
                                    ScrollViewer.create [
                                        Grid.row 2
                                        ScrollViewer.content (
                                            StackPanel.create [
                                                StackPanel.spacing 16.0
                                                StackPanel.children [
                                                    Button.create [
                                                        Button.content "← Back to Store"
                                                        Button.background Theme.bgSecondaryBrush
                                                        Button.foreground Theme.textSecondaryBrush
                                                        Button.padding (16.0, 10.0)
                                                        Button.cornerRadius 8.0
                                                        Button.onClick (fun _ -> showWishlist.Set false)
                                                    ]
                                                    Components.heading "❤️ Your Wishlist"
                                                    
                                                    if List.isEmpty wishlist.Current then
                                                        Border.create [
                                                            Border.padding 32.0
                                                            Border.background Theme.bgCardBrush
                                                            Border.cornerRadius 12.0
                                                            Border.child (
                                                                TextBlock.create [
                                                                    TextBlock.text "Your wishlist is empty. Click 🤍 on products to add them!"
                                                                    TextBlock.foreground Theme.textMutedBrush
                                                                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                                                                ]
                                                            )
                                                        ]
                                                    else
                                                        WrapPanel.create [
                                                            WrapPanel.orientation Orientation.Horizontal
                                                            WrapPanel.children [
                                                                for productId in wishlist.Current do
                                                                    match Database.getProductById productId with
                                                                    | Some p ->
                                                                        Border.create [
                                                                            Border.width 220.0
                                                                            Border.margin 8.0
                                                                            Border.padding 16.0
                                                                            Border.cornerRadius 12.0
                                                                            Border.background Theme.bgCardBrush
                                                                            Border.child (
                                                                                StackPanel.create [
                                                                                    StackPanel.spacing 8.0
                                                                                    StackPanel.children [
                                                                                        TextBlock.create [
                                                                                            TextBlock.text p.Name
                                                                                            TextBlock.fontWeight FontWeight.SemiBold
                                                                                            TextBlock.foreground Theme.textPrimaryBrush
                                                                                            TextBlock.textWrapping TextWrapping.Wrap
                                                                                        ]
                                                                                        TextBlock.create [
                                                                                            TextBlock.text (Pricing.formatPrice p.Price)
                                                                                            TextBlock.fontSize 20.0
                                                                                            TextBlock.fontWeight FontWeight.Bold
                                                                                            TextBlock.foreground Theme.accentSuccessBrush
                                                                                        ]
                                                                                        TextBlock.create [
                                                                                            TextBlock.text (if p.Stock > 0 then sprintf "In Stock: %d" p.Stock else "Out of Stock")
                                                                                            TextBlock.foreground (if p.Stock > 0 then Theme.textMutedBrush else Theme.accentDangerBrush)
                                                                                        ]
                                                                                        Button.create [
                                                                                            Button.content "🛒 Add to Cart"
                                                                                            Button.padding (16.0, 10.0)
                                                                                            Button.cornerRadius 8.0
                                                                                            Button.background Theme.accentPrimaryBrush
                                                                                            Button.foreground Theme.textPrimaryBrush
                                                                                            Button.horizontalAlignment HorizontalAlignment.Stretch
                                                                                            Button.isEnabled (p.Stock > 0)
                                                                                            Button.onClick (fun _ -> addFromWishlistToCart p.Id)
                                                                                        ]
                                                                                        Button.create [
                                                                                            Button.content "💔 Remove"
                                                                                            Button.padding (16.0, 10.0)
                                                                                            Button.cornerRadius 8.0
                                                                                            Button.background Theme.bgSecondaryBrush
                                                                                            Button.foreground Theme.textSecondaryBrush
                                                                                            Button.horizontalAlignment HorizontalAlignment.Stretch
                                                                                            Button.onClick (fun _ -> toggleWishlist p.Id)
                                                                                        ]
                                                                                    ]
                                                                                ]
                                                                            )
                                                                        ]
                                                                    | None -> ()
                                                            ]
                                                        ]
                                                ]
                                            ]
                                        )
                                    ]
                                else
                                    Grid.create [
                                        Grid.row 2
                                        Grid.rowDefinitions "Auto, *"
                                        Grid.children [
                                            // Search bar
                                            Grid.create [
                                                Grid.row 0
                                                Grid.columnDefinitions "*, Auto, Auto"
                                                Grid.margin (0.0, 0.0, 0.0, 16.0)
                                                Grid.children [
                                                    TextBox.create [
                                                        Grid.column 0
                                                        TextBox.watermark "🔍 Search..."
                                                        TextBox.text searchTerm.Current
                                                        TextBox.onTextChanged (fun t -> searchTerm.Set t)
                                                    ]
                                                    ComboBox.create [
                                                        Grid.column 1
                                                        ComboBox.width 150.0
                                                        ComboBox.margin (8.0, 0.0)
                                                        ComboBox.dataItems ["All"; "Electronics"; "Clothing"; "Food"; "Books"; "Other"]
                                                        ComboBox.selectedItem selectedCategory.Current
                                                        ComboBox.onSelectedItemChanged (fun i ->
                                                            match i with
                                                            | :? string as s -> selectedCategory.Set s
                                                            | _ -> ())
                                                    ]
                                                    Button.create [
                                                        Grid.column 2
                                                        Button.content "Search"
                                                        Button.padding (20.0, 10.0)
                                                        Button.cornerRadius 8.0
                                                        Button.background Theme.accentPrimaryBrush
                                                        Button.foreground Theme.textPrimaryBrush
                                                        Button.onClick (fun _ -> doSearch())
                                                    ]
                                                ]
                                            ]
                                            
                                            // Products grid
                                            ScrollViewer.create [
                                                Grid.row 1
                                                ScrollViewer.content (
                                                    WrapPanel.create [
                                                        WrapPanel.orientation Orientation.Horizontal
                                                        WrapPanel.children [
                                                            for p in products.Current do
                                                                Border.create [
                                                                    Border.dataContext (box p.Id)  // Store product ID in dataContext
                                                                    Border.width 220.0
                                                                    Border.margin 8.0
                                                                    Border.padding 16.0
                                                                    Border.cornerRadius 12.0
                                                                    Border.background Theme.bgCardBrush
                                                                    Border.child (
                                                                        StackPanel.create [
                                                                            StackPanel.spacing 8.0
                                                                            StackPanel.children [
                                                                                // Header with wishlist button
                                                                                Grid.create [
                                                                                    Grid.columnDefinitions "*, Auto"
                                                                                    Grid.children [
                                                                                        TextBlock.create [
                                                                                            Grid.column 0
                                                                                            TextBlock.text p.Name
                                                                                            TextBlock.fontWeight FontWeight.SemiBold
                                                                                            TextBlock.foreground Theme.textPrimaryBrush
                                                                                            TextBlock.textWrapping TextWrapping.Wrap
                                                                                        ]
                                                                                        Button.create [
                                                                                            Grid.column 1
                                                                                            Button.content (if isInWishlist p.Id then "❤️" else "🤍")
                                                                                            Button.background (SolidColorBrush(Colors.Transparent))
                                                                                            Button.fontSize 18.0
                                                                                            Button.padding (4.0, 0.0)
                                                                                            Button.tag (box p.Id)  // Store ID in tag
                                                                                            Button.onClick (fun e ->
                                                                                                let btn = e.Source :?> Button
                                                                                                let productId = btn.Tag :?> int
                                                                                                toggleWishlist productId)
                                                                                        ]
                                                                                    ]
                                                                                ]
                                                                                Border.create [
                                                                                    Border.padding (10.0, 4.0)
                                                                                    Border.cornerRadius 10.0
                                                                                    Border.background Theme.accentPrimaryBrush
                                                                                    Border.horizontalAlignment HorizontalAlignment.Left
                                                                                    Border.child (
                                                                                        TextBlock.create [
                                                                                            TextBlock.text (Category.toString p.Category)
                                                                                            TextBlock.fontSize 11.0
                                                                                            TextBlock.foreground Theme.textPrimaryBrush
                                                                                        ]
                                                                                    )
                                                                                ]
                                                                                TextBlock.create [
                                                                                    TextBlock.text (Pricing.formatPrice p.Price)
                                                                                    TextBlock.fontSize 22.0
                                                                                    TextBlock.fontWeight FontWeight.Bold
                                                                                    TextBlock.foreground Theme.accentSuccessBrush
                                                                                ]
                                                                                TextBlock.create [
                                                                                    TextBlock.text (sprintf "Stock: %d" p.Stock)
                                                                                    TextBlock.foreground Theme.textMutedBrush
                                                                                ]
                                                                                Button.create [
                                                                                    Button.content "🛒 Add to Cart"
                                                                                    Button.padding (16.0, 10.0)
                                                                                    Button.cornerRadius 8.0
                                                                                    Button.background Theme.accentPrimaryBrush
                                                                                    Button.foreground Theme.textPrimaryBrush
                                                                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                                                                    Button.isEnabled (p.Stock > 0)
                                                                                    Button.tag (box p.Id)  // Store ID in tag
                                                                                    Button.onClick (fun e ->
                                                                                        let btn = e.Source :?> Button
                                                                                        let productId = btn.Tag :?> int
                                                                                        addToCart productId)
                                                                                ]
                                                                            ]
                                                                        ]
                                                                    )
                                                                ]
                                                        ]
                                                    ]
                                                )
                                            ]
                                        ]
                                    ]
                            ]
                        ]
                        
                        // Cart sidebar
                        Border.create [
                            Grid.column 1
                            Border.background Theme.bgCardBrush
                            Border.padding 20.0
                            Border.child (
                                DockPanel.create [
                                    DockPanel.children [
                                        // Header
                                        StackPanel.create [
                                            DockPanel.dock Dock.Top
                                            StackPanel.margin (0.0, 0.0, 0.0, 16.0)
                                            StackPanel.children [
                                                TextBlock.create [
                                                    TextBlock.text "🛒 Your Cart"
                                                    TextBlock.fontSize 20.0
                                                    TextBlock.fontWeight FontWeight.SemiBold
                                                    TextBlock.foreground Theme.textPrimaryBrush
                                                ]
                                                TextBlock.create [
                                                    TextBlock.text (sprintf "%d items" (CartModule.itemCount displayCart))
                                                    TextBlock.foreground Theme.textMutedBrush
                                                ]
                                            ]
                                        ]
                                        
                                        // Bottom buttons
                                        StackPanel.create [
                                            DockPanel.dock Dock.Bottom
                                            StackPanel.spacing 12.0
                                            StackPanel.children [
                                                TextBox.create [
                                                    TextBox.watermark "Coupon code"
                                                    TextBox.text couponCode.Current
                                                    TextBox.onTextChanged (fun t -> couponCode.Set t)
                                                ]
                                                Border.create [
                                                    Border.padding 12.0
                                                    Border.cornerRadius 8.0
                                                    Border.background Theme.bgSecondaryBrush
                                                    Border.child (
                                                        StackPanel.create [
                                                            StackPanel.spacing 6.0
                                                            StackPanel.children [
                                                                Grid.create [
                                                                    Grid.columnDefinitions "*, Auto"
                                                                    Grid.children [
                                                                        TextBlock.create [
                                                                            Grid.column 0
                                                                            TextBlock.text "Subtotal"
                                                                            TextBlock.foreground Theme.textSecondaryBrush
                                                                        ]
                                                                        TextBlock.create [
                                                                            Grid.column 1
                                                                            TextBlock.text (Pricing.formatPrice displaySubtotal)
                                                                            TextBlock.foreground Theme.textSecondaryBrush
                                                                        ]
                                                                    ]
                                                                ]
                                                                if displayDiscount > 0m then
                                                                    Grid.create [
                                                                        Grid.columnDefinitions "*, Auto"
                                                                        Grid.children [
                                                                            TextBlock.create [
                                                                                Grid.column 0
                                                                                TextBlock.text "Discount"
                                                                                TextBlock.foreground Theme.accentSuccessBrush
                                                                            ]
                                                                            TextBlock.create [
                                                                                Grid.column 1
                                                                                TextBlock.text (sprintf "-$%.2f" displayDiscount)
                                                                                TextBlock.foreground Theme.accentSuccessBrush
                                                                            ]
                                                                        ]
                                                                    ]
                                                                Border.create [
                                                                    Border.height 1.0
                                                                    Border.background (SolidColorBrush(Color.Parse("#374151")))
                                                                    Border.margin (0.0, 4.0)
                                                                ]
                                                                Grid.create [
                                                                    Grid.columnDefinitions "*, Auto"
                                                                    Grid.children [
                                                                        TextBlock.create [
                                                                            Grid.column 0
                                                                            TextBlock.text "Total"
                                                                            TextBlock.fontWeight FontWeight.Bold
                                                                            TextBlock.foreground Theme.textPrimaryBrush
                                                                        ]
                                                                        TextBlock.create [
                                                                            Grid.column 1
                                                                            TextBlock.text (Pricing.formatPrice displayTotal)
                                                                            TextBlock.fontSize 20.0
                                                                            TextBlock.fontWeight FontWeight.Bold
                                                                            TextBlock.foreground Theme.accentSuccessBrush
                                                                        ]
                                                                    ]
                                                                ]
                                                            ]
                                                        ]
                                                    )
                                                ]
                                                Button.create [
                                                    Button.content "💳 Checkout"
                                                    Button.padding (16.0, 12.0)
                                                    Button.cornerRadius 8.0
                                                    Button.background Theme.accentPrimaryBrush
                                                    Button.foreground Theme.textPrimaryBrush
                                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                                    Button.onClick (fun _ -> checkout())
                                                ]
                                                Button.create [
                                                    Button.content "🗑️ Clear Cart"
                                                    Button.padding (16.0, 12.0)
                                                    Button.cornerRadius 8.0
                                                    Button.background Theme.bgSecondaryBrush
                                                    Button.foreground Theme.textSecondaryBrush
                                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                                    Button.onClick (fun _ -> clearCartFn())
                                                ]
                                                Button.create [
                                                    Button.content "📋 Order History"
                                                    Button.padding (16.0, 12.0)
                                                    Button.cornerRadius 8.0
                                                    Button.background Theme.bgSecondaryBrush
                                                    Button.foreground Theme.textSecondaryBrush
                                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                                    Button.onClick (fun _ ->
                                                        orders.Set (Database.getOrdersByUser user.Id)
                                                        showOrderHistory.Set true
                                                        showWishlist.Set false)
                                                ]
                                                Button.create [
                                                    Button.content (sprintf "❤️ Wishlist (%d)" (List.length wishlist.Current))
                                                    Button.padding (16.0, 12.0)
                                                    Button.cornerRadius 8.0
                                                    Button.background Theme.bgSecondaryBrush
                                                    Button.foreground Theme.textSecondaryBrush
                                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                                    Button.onClick (fun _ ->
                                                        loadWishlistData()
                                                        showWishlist.Set true
                                                        showOrderHistory.Set false)
                                                ]
                                            ]
                                        ]
                                        
                                        // Cart items
                                        ScrollViewer.create [
                                            ScrollViewer.content (
                                                StackPanel.create [
                                                    StackPanel.spacing 8.0
                                                    StackPanel.children [
                                                        for item in displayCart.Items do
                                                            match Catalog.getProduct catalog item.ProductId with
                                                            | Some p ->
                                                                Border.create [
                                                                    Border.dataContext (box item.ProductId)  // Store product ID
                                                                    Border.padding 12.0
                                                                    Border.cornerRadius 8.0
                                                                    Border.background Theme.bgSecondaryBrush
                                                                    Border.child (
                                                                        StackPanel.create [
                                                                            StackPanel.spacing 6.0
                                                                            StackPanel.children [
                                                                                TextBlock.create [
                                                                                    TextBlock.text p.Name
                                                                                    TextBlock.fontWeight FontWeight.SemiBold
                                                                                    TextBlock.foreground Theme.textPrimaryBrush
                                                                                ]
                                                                                Grid.create [
                                                                                    Grid.columnDefinitions "Auto, *, Auto"
                                                                                    Grid.children [
                                                                                        StackPanel.create [
                                                                                            Grid.column 0
                                                                                            StackPanel.orientation Orientation.Horizontal
                                                                                            StackPanel.spacing 8.0
                                                                                            StackPanel.children [
                                                                                                Button.create [
                                                                                                    Button.content "−"
                                                                                                    Button.width 28.0
                                                                                                    Button.height 28.0
                                                                                                    Button.tag (box item.ProductId)
                                                                                                    Button.onClick (fun e -> 
                                                                                                        let btn = e.Source :?> Button
                                                                                                        let productId = btn.Tag :?> int
                                                                                                        let freshCart = getCurrentCart()
                                                                                                        let currentQty = CartModule.getQuantity freshCart productId
                                                                                                        updateQty productId (currentQty - 1))
                                                                                                ]
                                                                                                TextBlock.create [
                                                                                                    TextBlock.text (string item.Quantity)
                                                                                                    TextBlock.foreground Theme.textPrimaryBrush
                                                                                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                                                                                ]
                                                                                                Button.create [
                                                                                                    Button.content "+"
                                                                                                    Button.width 28.0
                                                                                                    Button.height 28.0
                                                                                                    Button.tag (box item.ProductId)
                                                                                                    Button.onClick (fun e -> 
                                                                                                        let btn = e.Source :?> Button
                                                                                                        let productId = btn.Tag :?> int
                                                                                                        let freshCart = getCurrentCart()
                                                                                                        let currentQty = CartModule.getQuantity freshCart productId
                                                                                                        updateQty productId (currentQty + 1))
                                                                                                ]
                                                                                            ]
                                                                                        ]
                                                                                        TextBlock.create [
                                                                                            Grid.column 2
                                                                                            TextBlock.text (Pricing.formatPrice (p.Price * decimal item.Quantity))
                                                                                            TextBlock.foreground Theme.accentSuccessBrush
                                                                                            TextBlock.fontWeight FontWeight.SemiBold
                                                                                            TextBlock.verticalAlignment VerticalAlignment.Center
                                                                                        ]
                                                                                    ]
                                                                                ]
                                                                            ]
                                                                        ]
                                                                    )
                                                                ]
                                                            | None -> ()
                                                    ]
                                                ]
                                            )
                                        ]
                                    ]
                                ]
                            )
                        ]
                    ]
                ]
        )


/// Main window
type MainWindow() as this =
    inherit HostWindow()
    
    do
        base.Title <- "Simple Store"
        base.Width <- 1280.0
        base.Height <- 800.0
        base.MinWidth <- 1024.0
        base.MinHeight <- 700.0
        
        Database.initialize()
        this.Content <- Shell.view()
