namespace SimpleStore

open System
open System.IO
open System.Text.Json
open System.Text.Json.Serialization

/// JSON import/export operations
module JsonOperations =
    
    let private options = 
        let opts = JsonSerializerOptions()
        opts.WriteIndented <- true
        opts.PropertyNamingPolicy <- JsonNamingPolicy.CamelCase
        opts
    
    /// Product DTO for JSON serialization
    type ProductDto = {
        Id: int
        Name: string
        Description: string
        Price: decimal
        Category: string
        Stock: int
        ImagePath: string
    }
    
    /// Order DTO for JSON serialization
    type OrderDto = {
        Id: int
        UserId: int
        Items: CartItem list
        Total: decimal
        CouponCode: string
        Timestamp: string
    }
    
    /// Convert Product to DTO
    let productToDto (p: Product) : ProductDto =
        {
            Id = p.Id
            Name = p.Name
            Description = p.Description
            Price = p.Price
            Category = Category.toString p.Category
            Stock = p.Stock
            ImagePath = p.ImagePath |> Option.defaultValue ""
        }
    
    /// Convert DTO to Product
    let dtoToProduct (dto: ProductDto) : Product =
        {
            Id = dto.Id
            Name = dto.Name
            Description = dto.Description
            Price = dto.Price
            Category = Category.fromString dto.Category
            Stock = dto.Stock
            ImagePath = if String.IsNullOrEmpty(dto.ImagePath) then None else Some dto.ImagePath
        }
    
    /// Export products to JSON file
    let exportProducts (filePath: string) : bool =
        try
            let products = Database.getAllProducts() |> List.map productToDto
            let json = JsonSerializer.Serialize(products, options)
            File.WriteAllText(filePath, json)
            true
        with _ -> false
    
    /// Import products from JSON file
    let importProducts (filePath: string) : OperationResult<int> =
        try
            let json = File.ReadAllText(filePath)
            let dtos = JsonSerializer.Deserialize<ProductDto list>(json, options)
            let mutable count = 0
            for dto in dtos do
                let product = dtoToProduct dto
                match Database.addProduct product with
                | Success _ -> count <- count + 1
                | Failure _ -> ()
            Success count
        with
        | ex -> Failure ex.Message
    
    /// Export order to JSON
    let exportOrder (order: Order) (filePath: string) : bool =
        try
            let dto = {
                Id = order.Id
                UserId = order.UserId
                Items = order.Items
                Total = order.Total
                CouponCode = order.CouponCode |> Option.defaultValue ""
                Timestamp = order.Timestamp.ToString("o")
            }
            let json = JsonSerializer.Serialize(dto, options)
            File.WriteAllText(filePath, json)
            true
        with _ -> false
    
    /// Export all orders to JSON
    let exportAllOrders (filePath: string) : bool =
        try
            let orders = 
                Database.getAllOrders() 
                |> List.map (fun o -> {
                    Id = o.Id
                    UserId = o.UserId
                    Items = o.Items
                    Total = o.Total
                    CouponCode = o.CouponCode |> Option.defaultValue ""
                    Timestamp = o.Timestamp.ToString("o")
                })
            let json = JsonSerializer.Serialize(orders, options)
            File.WriteAllText(filePath, json)
            true
        with _ -> false
    
    /// Get data directory path
    let getDataPath () : string =
        let path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data")
        if not (Directory.Exists(path)) then
            Directory.CreateDirectory(path) |> ignore
        path
    
    /// Get orders export directory (in project source folder, separate from database)
    let getOrdersPath () : string =
        // Navigate up from bin/Debug/net8.0 to SimpleStore project folder
        let baseDir = AppDomain.CurrentDomain.BaseDirectory
        let projectDir = Path.Combine(baseDir, "..", "..", "..")
        let ordersPath = Path.Combine(projectDir, "data", "orders")
        let fullPath = Path.GetFullPath(ordersPath)
        if not (Directory.Exists(fullPath)) then
            Directory.CreateDirectory(fullPath) |> ignore
        fullPath
    
    /// Detailed order item for summary
    type OrderItemSummary = {
        ProductId: int
        ProductName: string
        Category: string
        UnitPrice: decimal
        Quantity: int
        LineTotal: decimal
    }
    
    /// Detailed order summary for export
    type OrderSummaryDto = {
        OrderId: int
        CustomerUsername: string
        OrderDate: string
        Items: OrderItemSummary list
        Subtotal: decimal
        CouponCode: string
        DiscountPercent: decimal
        DiscountAmount: decimal
        Total: decimal
    }
    
    /// Save order summary with full product details as JSON
    let saveOrderSummary (order: Order) (catalog: Map<int, Product>) (username: string) : OperationResult<string> =
        try
            // Calculate subtotal
            let subtotal = 
                order.Items 
                |> List.sumBy (fun item -> 
                    match Map.tryFind item.ProductId catalog with
                    | Some p -> p.Price * decimal item.Quantity
                    | None -> 0m)
            
            // Get coupon discount
            let (discountPercent, discountAmount) = 
                match order.CouponCode with
                | Some code -> 
                    match Coupons.validate code with
                    | Some coupon -> (coupon.DiscountPercent, subtotal * coupon.DiscountPercent / 100m)
                    | None -> (0m, 0m)
                | None -> (0m, 0m)
            
            // Build detailed items list
            let itemSummaries = 
                order.Items 
                |> List.choose (fun item -> 
                    match Map.tryFind item.ProductId catalog with
                    | Some p -> 
                        Some {
                            ProductId = p.Id
                            ProductName = p.Name
                            Category = Category.toString p.Category
                            UnitPrice = p.Price
                            Quantity = item.Quantity
                            LineTotal = p.Price * decimal item.Quantity
                        }
                    | None -> None)
            
            let summary = {
                OrderId = order.Id
                CustomerUsername = username
                OrderDate = order.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
                Items = itemSummaries
                Subtotal = subtotal
                CouponCode = order.CouponCode |> Option.defaultValue ""
                DiscountPercent = discountPercent
                DiscountAmount = discountAmount
                Total = order.Total
            }
            
            // Save to file in orders folder (separate from database)
            let ordersPath = getOrdersPath()
            let fileName = sprintf "order_%d_%s.json" order.Id (order.Timestamp.ToString("yyyyMMdd_HHmmss"))
            let filePath = Path.Combine(ordersPath, fileName)
            let json = JsonSerializer.Serialize(summary, options)
            File.WriteAllText(filePath, json)
            Success filePath
        with
        | ex -> Failure ex.Message
