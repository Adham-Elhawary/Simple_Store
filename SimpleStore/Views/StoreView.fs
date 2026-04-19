namespace SimpleStore.Views

open System
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout
open Avalonia.Media
open SimpleStore

/// Customer store view with internal state management
module StoreView =
    
    /// Create the store view as a Component with internal state
    let view (user: User) (onLogout: unit -> unit) =
        Component(fun ctx ->
            // Internal state hooks - these persist across re-renders
            let products = ctx.useState (Database.getAllProducts() |> Search.inStockOnly)
            let cart = ctx.useState (CartModule.empty user.Id)
            let couponCode = ctx.useState ""
            let searchTerm = ctx.useState ""
            let selectedCategory = ctx.useState "All"
            let statusMessage = ctx.useState ""
            let showOrderHistory = ctx.useState false
            let orders = ctx.useState<Order list> []
            
            // Helper to get catalog
            let getCatalog () = Catalog.loadCatalog()
            
            // Cart operations
            let addToCart (productId: int) =
                match Database.getProductById productId with
                | Some p when p.Stock > 0 ->
                    cart.Set (CartModule.addItem cart.Current productId 1)
                    statusMessage.Set (sprintf "Added '%s' to cart" p.Name)
                | _ -> 
                    statusMessage.Set "Cannot add item"
            
            let removeFromCart (productId: int) =
                cart.Set (CartModule.removeItem cart.Current productId)
            
            let updateQuantity (productId: int) (qty: int) =
                if qty <= 0 then
                    cart.Set (CartModule.removeItem cart.Current productId)
                else
                    cart.Set (CartModule.updateQuantity cart.Current productId qty)
            
            let clearCart () =
                cart.Set (CartModule.clear cart.Current)
                statusMessage.Set "Cart cleared"
            
            let doSearch () =
                let allProducts = Database.getAllProducts() |> Search.inStockOnly
                let filtered =
                    allProducts
                    |> (fun ps -> if String.IsNullOrWhiteSpace(searchTerm.Current) then ps else Search.byName ps searchTerm.Current)
                    |> (fun ps -> if selectedCategory.Current = "All" then ps else Search.byCategory ps (Category.fromString selectedCategory.Current))
                products.Set filtered
            
            let checkout () =
                if CartModule.isEmpty cart.Current then
                    statusMessage.Set "Cart is empty"
                else
                    let catalog = getCatalog()
                    let code = if String.IsNullOrWhiteSpace(couponCode.Current) then None else Some couponCode.Current
                    let (_, total) = Pricing.calculateTotal catalog cart.Current code
                    let order = {
                        Id = 0; UserId = user.Id
                        Items = cart.Current.Items; Total = total
                        CouponCode = code; Timestamp = DateTime.Now
                    }
                    match Database.saveOrder order with
                    | Success o ->
                        // Update stock
                        for item in cart.Current.Items do
                            match Catalog.getProduct catalog item.ProductId with
                            | Some p -> Database.updateStock p.Id (p.Stock - item.Quantity) |> ignore
                            | None -> ()
                        cart.Set (CartModule.empty user.Id)
                        couponCode.Set ""
                        products.Set (Database.getAllProducts() |> Search.inStockOnly)
                        statusMessage.Set (sprintf "Order #%d placed successfully!" o.Id)
                    | Failure e -> 
                        statusMessage.Set (sprintf "Checkout failed: %s" e)
            
            // Product card
            let productCard (product: Product) =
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
                                    TextBlock.text product.Name
                                    TextBlock.fontWeight FontWeight.SemiBold
                                    TextBlock.foreground Theme.textPrimaryBrush
                                    TextBlock.textWrapping TextWrapping.Wrap
                                ]
                                Border.create [
                                    Border.padding (10.0, 4.0)
                                    Border.cornerRadius 10.0
                                    Border.background Theme.accentPrimaryBrush
                                    Border.horizontalAlignment HorizontalAlignment.Left
                                    Border.child (
                                        TextBlock.create [
                                            TextBlock.text (Category.toString product.Category)
                                            TextBlock.fontSize 11.0
                                            TextBlock.foreground Theme.textPrimaryBrush
                                        ]
                                    )
                                ]
                                TextBlock.create [
                                    TextBlock.text (Pricing.formatPrice product.Price)
                                    TextBlock.fontSize 22.0
                                    TextBlock.fontWeight FontWeight.Bold
                                    TextBlock.foreground Theme.accentSuccessBrush
                                ]
                                TextBlock.create [
                                    TextBlock.text (sprintf "In Stock: %d" product.Stock)
                                    TextBlock.foreground Theme.textMutedBrush
                                ]
                                Button.create [
                                    Button.content "🛒 Add to Cart"
                                    Button.padding (16.0, 10.0)
                                    Button.cornerRadius 8.0
                                    Button.background Theme.accentPrimaryBrush
                                    Button.foreground Theme.textPrimaryBrush
                                    Button.horizontalAlignment HorizontalAlignment.Stretch
                                    Button.isEnabled (product.Stock > 0)
                                    Button.onClick (fun _ -> addToCart product.Id)
                                ]
                            ]
                        ]
                    )
                ]
            
            // Cart sidebar
            let cartSidebar () =
                let catalog = getCatalog()
                let code = if String.IsNullOrWhiteSpace(couponCode.Current) then None else Some couponCode.Current
                let (subtotal, total) = Pricing.calculateTotal catalog cart.Current code
                let discount = subtotal - total
                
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
                                            TextBlock.text (sprintf "%d items" (CartModule.itemCount cart.Current))
                                            TextBlock.foreground Theme.textMutedBrush
                                        ]
                                    ]
                                ]
                                
                                // Bottom section with totals and buttons
                                StackPanel.create [
                                    DockPanel.dock Dock.Bottom
                                    StackPanel.spacing 12.0
                                    StackPanel.children [
                                        // Coupon input
                                        TextBox.create [
                                            TextBox.watermark "Enter coupon code"
                                            TextBox.text couponCode.Current
                                            TextBox.onTextChanged (fun text -> couponCode.Set text)
                                        ]
                                        
                                        // Totals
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
                                                                    TextBlock.text (Pricing.formatPrice subtotal)
                                                                    TextBlock.foreground Theme.textSecondaryBrush
                                                                ]
                                                            ]
                                                        ]
                                                        if discount > 0m then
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
                                                                        TextBlock.text (sprintf "-$%.2f" discount)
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
                                                                    TextBlock.text (Pricing.formatPrice total)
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
                                        
                                        // Buttons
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
                                            Button.onClick (fun _ -> clearCart())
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
                                                showOrderHistory.Set true)
                                        ]
                                    ]
                                ]
                                
                                // Cart items (center area)
                                ScrollViewer.create [
                                    ScrollViewer.content (
                                        StackPanel.create [
                                            StackPanel.spacing 8.0
                                            StackPanel.children [
                                                for item in cart.Current.Items do
                                                    match Catalog.getProduct catalog item.ProductId with
                                                    | Some p ->
                                                        Border.create [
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
                                                                                            Button.onClick (fun _ -> updateQuantity p.Id (item.Quantity - 1))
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
                                                                                            Button.onClick (fun _ -> updateQuantity p.Id (item.Quantity + 1))
                                                                                        ]
                                                                                    ]
                                                                                ]
                                                                                TextBlock.create [
                                                                                    Grid.column 2
                                                                                    TextBlock.text (Pricing.formatPrice (p.Price * decimal item.Quantity))
                                                                                    TextBlock.foreground Theme.accentSuccessBrush
                                                                                    TextBlock.fontWeight FontWeight.SemiBold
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
            
            // Order history panel
            let orderHistoryPanel () =
                StackPanel.create [
                    StackPanel.spacing 16.0
                    StackPanel.children [
                        Button.create [
                            Button.content "← Back to Store"
                            Button.background Theme.bgSecondaryBrush
                            Button.foreground Theme.textSecondaryBrush
                            Button.padding (16.0, 10.0)
                            Button.cornerRadius 8.0
                            Button.onClick (fun _ -> showOrderHistory.Set false)
                        ]
                        Components.heading "📋 Your Order History"
                        
                        if List.isEmpty orders.Current then
                            Components.label "No orders yet. Start shopping!"
                        else
                            for o in orders.Current do
                                Border.create [
                                    Border.padding 16.0
                                    Border.cornerRadius 12.0
                                    Border.background Theme.bgCardBrush
                                    Border.margin (0.0, 4.0)
                                    Border.child (
                                        StackPanel.create [
                                            StackPanel.children [
                                                Grid.create [
                                                    Grid.columnDefinitions "*, Auto"
                                                    Grid.children [
                                                        TextBlock.create [
                                                            Grid.column 0
                                                            TextBlock.text (sprintf "Order #%d" o.Id)
                                                            TextBlock.fontWeight FontWeight.Bold
                                                            TextBlock.foreground Theme.textPrimaryBrush
                                                        ]
                                                        TextBlock.create [
                                                            Grid.column 1
                                                            TextBlock.text (Pricing.formatPrice o.Total)
                                                            TextBlock.fontSize 18.0
                                                            TextBlock.fontWeight FontWeight.Bold
                                                            TextBlock.foreground Theme.accentSuccessBrush
                                                        ]
                                                    ]
                                                ]
                                                TextBlock.create [
                                                    TextBlock.text (o.Timestamp.ToString("MMMM dd, yyyy HH:mm"))
                                                    TextBlock.foreground Theme.textMutedBrush
                                                ]
                                                match o.CouponCode with
                                                | Some code ->
                                                    TextBlock.create [
                                                        TextBlock.text (sprintf "Coupon: %s" code)
                                                        TextBlock.foreground Theme.accentSuccessBrush
                                                    ]
                                                | None -> ()
                                            ]
                                        ]
                                    )
                                ]
                    ]
                ]
            
            // Main layout
            Grid.create [
                Grid.columnDefinitions "*, 350"
                Grid.background Theme.bgPrimaryBrush
                Grid.children [
                    // Main store area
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
                                        Button.onClick (fun _ -> onLogout())
                                    ]
                                ]
                            ]
                            
                            // Status message
                            if not (String.IsNullOrEmpty(statusMessage.Current)) then
                                Border.create [
                                    Grid.row 1
                                    Border.padding (16.0, 12.0)
                                    Border.cornerRadius 8.0
                                    Border.background Theme.bgCardBrush
                                    Border.margin (0.0, 0.0, 0.0, 16.0)
                                    Border.child (Components.successText statusMessage.Current)
                                ]
                            
                            // Content area
                            if showOrderHistory.Current then
                                ScrollViewer.create [
                                    Grid.row 2
                                    ScrollViewer.content (orderHistoryPanel())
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
                                                    TextBox.watermark "🔍 Search products..."
                                                    TextBox.text searchTerm.Current
                                                    TextBox.onTextChanged (fun text -> searchTerm.Set text)
                                                ]
                                                ComboBox.create [
                                                    Grid.column 1
                                                    ComboBox.width 150.0
                                                    ComboBox.margin (8.0, 0.0)
                                                    ComboBox.dataItems ["All"; "Electronics"; "Clothing"; "Food"; "Books"; "Other"]
                                                    ComboBox.selectedItem selectedCategory.Current
                                                    ComboBox.onSelectedItemChanged (fun item ->
                                                        match item with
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
                                                            productCard p
                                                    ]
                                                ]
                                            )
                                        ]
                                    ]
                                ]
                        ]
                    ]
                    
                    // Cart sidebar
                    cartSidebar()
                ]
            ]
        )
