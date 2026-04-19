namespace SimpleStore.Views

open System
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout
open Avalonia.Media
open SimpleStore

/// Admin dashboard view with internal state management
module AdminView =
    
    type Tab = Analytics | Products | Coupons | Users | Orders
    
    /// Create the admin view as a Component with internal state
    let view (user: User) (onLogout: unit -> unit) =
        Component(fun ctx ->
            // Internal state hooks
            let activeTab = ctx.useState Analytics
            let products = ctx.useState (Database.getAllProducts())
            let coupons = ctx.useState (Database.getAllCoupons())
            let users = ctx.useState (Database.getAllUsers())
            let ordersData = ctx.useState (Database.getAllOrders())
            let statusMessage = ctx.useState ""
            
            // Form fields
            let newProductName = ctx.useState ""
            let newProductPrice = ctx.useState ""
            let newProductStock = ctx.useState ""
            let newProductCategory = ctx.useState "Other"
            let newCouponCode = ctx.useState ""
            let newCouponDiscount = ctx.useState ""
            
            let refreshData () =
                products.Set (Database.getAllProducts())
                coupons.Set (Database.getAllCoupons())
                users.Set (Database.getAllUsers())
                ordersData.Set (Database.getAllOrders())
            
            let addProduct () =
                match Decimal.TryParse(newProductPrice.Current), Int32.TryParse(newProductStock.Current) with
                | (true, price), (true, stock) when not (String.IsNullOrWhiteSpace(newProductName.Current)) ->
                    let product = {
                        Id = 0; Name = newProductName.Current; Description = ""
                        Price = price; Category = Category.fromString newProductCategory.Current
                        Stock = stock; ImagePath = None
                    }
                    match Database.addProduct product with
                    | Success _ ->
                        refreshData()
                        newProductName.Set ""
                        newProductPrice.Set ""
                        newProductStock.Set ""
                        statusMessage.Set "Product added!"
                    | Failure e -> statusMessage.Set e
                | _ -> statusMessage.Set "Invalid input - check price and stock"
            
            let deleteProduct (id: int) =
                Database.deleteProduct id |> ignore
                refreshData()
                statusMessage.Set "Product deleted"
            
            let addCoupon () =
                match Decimal.TryParse(newCouponDiscount.Current) with
                | true, discount when not (String.IsNullOrWhiteSpace(newCouponCode.Current)) ->
                    match Coupons.create newCouponCode.Current discount None with
                    | Success _ ->
                        refreshData()
                        newCouponCode.Set ""
                        newCouponDiscount.Set ""
                        statusMessage.Set "Coupon created!"
                    | Failure e -> statusMessage.Set e
                | _ -> statusMessage.Set "Invalid input"
            
            let deleteCoupon (id: int) =
                Coupons.deactivate id |> ignore
                refreshData()
                statusMessage.Set "Coupon deactivated"
            
            let deleteUser (id: int) =
                if id <> user.Id then
                    Database.deleteUser id |> ignore
                    refreshData()
                    statusMessage.Set "User deleted"
                else
                    statusMessage.Set "Cannot delete yourself"
            
            // Analytics panel
            let analyticsPanel () =
                let summary = Analytics.getDashboardSummary()
                StackPanel.create [
                    StackPanel.spacing 16.0
                    StackPanel.children [
                        Components.heading "📊 Analytics Dashboard"
                        WrapPanel.create [
                            WrapPanel.orientation Orientation.Horizontal
                            WrapPanel.children [
                                for (title, value, color) in [
                                    ("Total Revenue", Pricing.formatPrice summary.TotalRevenue, Theme.accentSuccessBrush)
                                    ("Orders", string summary.OrderCount, Theme.textPrimaryBrush)
                                    ("Users", string summary.UserCount, Theme.textPrimaryBrush)
                                    ("Products", string summary.ProductCount, Theme.textPrimaryBrush)
                                    ("Active Coupons", string summary.ActiveCouponCount, Theme.textPrimaryBrush)
                                ] do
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
                                                        TextBlock.fontSize 14.0
                                                    ]
                                                    TextBlock.create [
                                                        TextBlock.text value
                                                        TextBlock.fontSize 32.0
                                                        TextBlock.fontWeight FontWeight.Bold
                                                        TextBlock.foreground color
                                                    ]
                                                ]
                                            ]
                                        )
                                    ]
                            ]
                        ]
                    ]
                ]
            
            // Products panel
            let productsPanel () =
                StackPanel.create [
                    StackPanel.spacing 16.0
                    StackPanel.children [
                        Components.heading "📦 Products"
                        Components.card [
                            Components.subheading "Add New Product"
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
                                        ComboBox.onSelectedItemChanged (fun item ->
                                            match item with
                                            | :? string as s -> newProductCategory.Set s
                                            | _ -> ())
                                    ]
                                ]
                            ]
                            Components.styledButton "➕ Add Product" true (fun () -> addProduct())
                        ]
                        ScrollViewer.create [
                            ScrollViewer.maxHeight 400.0
                            ScrollViewer.content (
                                StackPanel.create [
                                    StackPanel.spacing 8.0
                                    StackPanel.children [
                                        for p in products.Current do
                                            Border.create [
                                                Border.padding 16.0
                                                Border.cornerRadius 8.0
                                                Border.background Theme.bgCardBrush
                                                Border.child (
                                                    Grid.create [
                                                        Grid.columnDefinitions "*, Auto, Auto, Auto"
                                                        Grid.children [
                                                            StackPanel.create [
                                                                Grid.column 0
                                                                StackPanel.children [
                                                                    TextBlock.create [
                                                                        TextBlock.text p.Name
                                                                        TextBlock.fontWeight FontWeight.SemiBold
                                                                        TextBlock.foreground Theme.textPrimaryBrush
                                                                    ]
                                                                    TextBlock.create [
                                                                        TextBlock.text (Category.toString p.Category)
                                                                        TextBlock.foreground Theme.textMutedBrush
                                                                    ]
                                                                ]
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 1
                                                                TextBlock.text (Pricing.formatPrice p.Price)
                                                                TextBlock.foreground Theme.accentSuccessBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                                TextBlock.margin (16.0, 0.0)
                                                            ]
                                                            TextBlock.create [
                                                                Grid.column 2
                                                                TextBlock.text (sprintf "Stock: %d" p.Stock)
                                                                TextBlock.foreground Theme.textSecondaryBrush
                                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                                TextBlock.margin (16.0, 0.0)
                                                            ]
                                                            Button.create [
                                                                Grid.column 3
                                                                Button.content "🗑️"
                                                                Button.background Theme.accentDangerBrush
                                                                Button.foreground Theme.textPrimaryBrush
                                                                Button.padding (12.0, 8.0)
                                                                Button.cornerRadius 6.0
                                                                Button.onClick (fun _ -> deleteProduct p.Id)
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
            
            // Coupons panel
            let couponsPanel () =
                StackPanel.create [
                    StackPanel.spacing 16.0
                    StackPanel.children [
                        Components.heading "🎫 Coupons"
                        Components.card [
                            Components.subheading "Create Coupon"
                            Components.styledInput "Coupon Code (e.g., SAVE20)" newCouponCode.Current (fun t -> newCouponCode.Set t)
                            Components.styledInput "Discount %" newCouponDiscount.Current (fun t -> newCouponDiscount.Set t)
                            Components.styledButton "➕ Create Coupon" true (fun () -> addCoupon())
                        ]
                        for c in coupons.Current do
                            Border.create [
                                Border.padding 16.0
                                Border.cornerRadius 8.0
                                Border.background Theme.bgCardBrush
                                Border.margin (0.0, 4.0)
                                Border.child (
                                    Grid.create [
                                        Grid.columnDefinitions "*, Auto, Auto"
                                        Grid.children [
                                            StackPanel.create [
                                                Grid.column 0
                                                StackPanel.children [
                                                    TextBlock.create [
                                                        TextBlock.text c.Code
                                                        TextBlock.fontWeight FontWeight.Bold
                                                        TextBlock.foreground Theme.textPrimaryBrush
                                                    ]
                                                    TextBlock.create [
                                                        TextBlock.text (sprintf "%.0f%% off" c.DiscountPercent)
                                                        TextBlock.foreground Theme.accentSuccessBrush
                                                    ]
                                                ]
                                            ]
                                            TextBlock.create [
                                                Grid.column 1
                                                TextBlock.text (if c.IsActive then "Active" else "Inactive")
                                                TextBlock.foreground (if c.IsActive then Theme.accentSuccessBrush else Theme.textMutedBrush)
                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                                TextBlock.margin (16.0, 0.0)
                                            ]
                                            Button.create [
                                                Grid.column 2
                                                Button.content "🗑️"
                                                Button.background Theme.accentDangerBrush
                                                Button.foreground Theme.textPrimaryBrush
                                                Button.padding (12.0, 8.0)
                                                Button.cornerRadius 6.0
                                                Button.onClick (fun _ -> deleteCoupon c.Id)
                                            ]
                                        ]
                                    ]
                                )
                            ]
                    ]
                ]
            
            // Users panel
            let usersPanel () =
                StackPanel.create [
                    StackPanel.spacing 16.0
                    StackPanel.children [
                        Components.heading "👥 Users"
                        for u in users.Current do
                            Border.create [
                                Border.padding 16.0
                                Border.cornerRadius 8.0
                                Border.background Theme.bgCardBrush
                                Border.margin (0.0, 4.0)
                                Border.child (
                                    Grid.create [
                                        Grid.columnDefinitions "*, Auto, Auto"
                                        Grid.children [
                                            TextBlock.create [
                                                Grid.column 0
                                                TextBlock.text u.Username
                                                TextBlock.fontWeight FontWeight.SemiBold
                                                TextBlock.foreground Theme.textPrimaryBrush
                                                TextBlock.verticalAlignment VerticalAlignment.Center
                                            ]
                                            Border.create [
                                                Grid.column 1
                                                Border.padding (12.0, 6.0)
                                                Border.cornerRadius 12.0
                                                Border.background (if u.Role = Admin then Theme.accentPrimaryBrush else Theme.bgSecondaryBrush)
                                                Border.margin (16.0, 0.0)
                                                Border.child (
                                                    TextBlock.create [
                                                        TextBlock.text (Role.toString u.Role)
                                                        TextBlock.foreground Theme.textPrimaryBrush
                                                        TextBlock.fontSize 12.0
                                                    ]
                                                )
                                            ]
                                            if u.Id <> user.Id then
                                                Button.create [
                                                    Grid.column 2
                                                    Button.content "🗑️"
                                                    Button.background Theme.accentDangerBrush
                                                    Button.foreground Theme.textPrimaryBrush
                                                    Button.padding (12.0, 8.0)
                                                    Button.cornerRadius 6.0
                                                    Button.onClick (fun _ -> deleteUser u.Id)
                                                ]
                                        ]
                                    ]
                                )
                            ]
                    ]
                ]
            
            // Orders panel
            let ordersPanel () =
                StackPanel.create [
                    StackPanel.spacing 16.0
                    StackPanel.children [
                        Components.heading "📋 Orders"
                        if List.isEmpty ordersData.Current then
                            Components.label "No orders yet"
                        else
                            for o in ordersData.Current do
                                Border.create [
                                    Border.padding 16.0
                                    Border.cornerRadius 8.0
                                    Border.background Theme.bgCardBrush
                                    Border.margin (0.0, 4.0)
                                    Border.child (
                                        Grid.create [
                                            Grid.columnDefinitions "Auto, *, Auto, Auto"
                                            Grid.children [
                                                TextBlock.create [
                                                    Grid.column 0
                                                    TextBlock.text (sprintf "#%d" o.Id)
                                                    TextBlock.fontWeight FontWeight.Bold
                                                    TextBlock.foreground Theme.textPrimaryBrush
                                                    TextBlock.margin (0.0, 0.0, 16.0, 0.0)
                                                ]
                                                TextBlock.create [
                                                    Grid.column 1
                                                    TextBlock.text (sprintf "User #%d" o.UserId)
                                                    TextBlock.foreground Theme.textSecondaryBrush
                                                ]
                                                TextBlock.create [
                                                    Grid.column 2
                                                    TextBlock.text (Pricing.formatPrice o.Total)
                                                    TextBlock.foreground Theme.accentSuccessBrush
                                                    TextBlock.fontWeight FontWeight.SemiBold
                                                    TextBlock.margin (16.0, 0.0)
                                                ]
                                                TextBlock.create [
                                                    Grid.column 3
                                                    TextBlock.text (o.Timestamp.ToShortDateString())
                                                    TextBlock.foreground Theme.textMutedBrush
                                                ]
                                            ]
                                        ]
                                    )
                                ]
                    ]
                ]
            
            // Main layout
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
                                    // Header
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
                                                TextBlock.margin (0.0, 4.0, 0.0, 0.0)
                                            ]
                                            TextBlock.create [
                                                TextBlock.text (sprintf "Hello, %s" user.Username)
                                                TextBlock.foreground Theme.textSecondaryBrush
                                                TextBlock.margin (0.0, 16.0, 0.0, 0.0)
                                            ]
                                        ]
                                    ]
                                    
                                    // Logout button at bottom
                                    Button.create [
                                        DockPanel.dock Dock.Bottom
                                        Button.content "🚪 Logout"
                                        Button.padding (16.0, 12.0)
                                        Button.cornerRadius 8.0
                                        Button.background Theme.accentDangerBrush
                                        Button.foreground Theme.textPrimaryBrush
                                        Button.horizontalAlignment HorizontalAlignment.Stretch
                                        Button.horizontalContentAlignment HorizontalAlignment.Left
                                        Button.onClick (fun _ -> onLogout())
                                    ]
                                    
                                    // Navigation
                                    StackPanel.create [
                                        StackPanel.spacing 4.0
                                        StackPanel.children [
                                            Components.menuButton "📊" "Analytics" (activeTab.Current = Analytics) (fun () -> activeTab.Set Analytics)
                                            Components.menuButton "📦" "Products" (activeTab.Current = Products) (fun () -> activeTab.Set Products)
                                            Components.menuButton "🎫" "Coupons" (activeTab.Current = Coupons) (fun () -> activeTab.Set Coupons)
                                            Components.menuButton "👥" "Users" (activeTab.Current = Users) (fun () -> activeTab.Set Users)
                                            Components.menuButton "📋" "Orders" (activeTab.Current = Orders) (fun () -> activeTab.Set Orders)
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
                                StackPanel.children [
                                    // Status message
                                    if not (String.IsNullOrEmpty(statusMessage.Current)) then
                                        Border.create [
                                            Border.padding (16.0, 12.0)
                                            Border.cornerRadius 8.0
                                            Border.background Theme.bgSecondaryBrush
                                            Border.margin (0.0, 0.0, 0.0, 16.0)
                                            Border.child (Components.successText statusMessage.Current)
                                        ]
                                    
                                    // Content based on tab
                                    match activeTab.Current with
                                    | Analytics -> analyticsPanel()
                                    | Products -> productsPanel()
                                    | Coupons -> couponsPanel()
                                    | Users -> usersPanel()
                                    | Orders -> ordersPanel()
                                ]
                            ]
                        )
                    ]
                ]
            ]
        )
