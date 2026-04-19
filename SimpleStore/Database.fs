namespace SimpleStore

open System
open System.IO
open Microsoft.Data.Sqlite

/// Database operations for SQLite - FINAL FIX with Transactions
module Database =
    
    let getDbPath () =
        let dataPath = @"C:\Users\Saiko-Store\Downloads\PL3 Porject\SimpleStore\data"
        
        if not (Directory.Exists(dataPath)) then
            Directory.CreateDirectory(dataPath) |> ignore
            printfn "📁 Created directory: %s" dataPath
        
        let dbPath = Path.Combine(dataPath, "store.db")
        dbPath
    
    let private getConnectionString () = 
        let dbPath = getDbPath()
        printfn "📊 DATABASE: %s" dbPath
        sprintf "Data Source=%s;Mode=ReadWriteCreate" dbPath
    
    let getConnection () = 
        new SqliteConnection(getConnectionString())
    
    // ⭐ NEW: Force WAL checkpoint to ensure writes are committed
    let forceCheckpoint () =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "PRAGMA wal_checkpoint(FULL)"
            cmd.ExecuteNonQuery() |> ignore
            printfn "✓ Database checkpoint completed"
        with ex ->
            printfn "⚠️  Checkpoint warning: %s" ex.Message
    
    let testDatabaseWrites () =
        printfn "\n🔧 Testing database writes..."
        try
            use conn = getConnection()
            conn.Open()
            
            // Start a transaction
            use transaction = conn.BeginTransaction()
            
            let testCmd = conn.CreateCommand()
            testCmd.Transaction <- transaction
            testCmd.CommandText <- """
                INSERT INTO Products (Name, Description, Price, Category, Stock) 
                VALUES ('__TEST__', 'Test product', 1.0, 'Books', 1)
            """
            let insertResult = testCmd.ExecuteNonQuery()
            printfn "   ✓ Insert: %d row(s) affected" insertResult
            
            let deleteCmd = conn.CreateCommand()
            deleteCmd.Transaction <- transaction
            deleteCmd.CommandText <- "DELETE FROM Products WHERE Name = '__TEST__'"
            let deleteResult = deleteCmd.ExecuteNonQuery()
            printfn "   ✓ Delete: %d row(s) affected" deleteResult
            
            // Commit the transaction
            transaction.Commit()
            
            printfn "✅ Database writes are working!\n"
            true
        with ex ->
            printfn "❌ Database write test FAILED: %s\n" ex.Message
            false
    
    let initialize () =
        printfn "\n🚀 Initializing database..."
        use conn = getConnection()
        try
            conn.Open()
            printfn "✓ Connection opened"
            
            let cmd = conn.CreateCommand()
            cmd.CommandText <- """
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    Role TEXT NOT NULL
                );
                
                CREATE TABLE IF NOT EXISTS Products (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Description TEXT,
                    Price REAL NOT NULL,
                    Category TEXT NOT NULL,
                    Stock INTEGER NOT NULL,
                    ImagePath TEXT
                );
                
                CREATE TABLE IF NOT EXISTS Coupons (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Code TEXT UNIQUE NOT NULL,
                    DiscountPercent REAL NOT NULL,
                    ExpiryDate TEXT,
                    IsActive INTEGER NOT NULL
                );
                
                CREATE TABLE IF NOT EXISTS Orders (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    ItemsJson TEXT NOT NULL,
                    Total REAL NOT NULL,
                    CouponCode TEXT,
                    Timestamp TEXT NOT NULL,
                    FOREIGN KEY (UserId) REFERENCES Users(Id)
                );
                
                CREATE TABLE IF NOT EXISTS Wishlist (
                    UserId INTEGER NOT NULL,
                    ProductId INTEGER NOT NULL,
                    PRIMARY KEY (UserId, ProductId)
                );
            """
            cmd.ExecuteNonQuery() |> ignore
            printfn "✓ Tables created/verified"
            
            // Create default admin if not exists
            let checkAdmin = conn.CreateCommand()
            checkAdmin.CommandText <- "SELECT COUNT(*) FROM Users WHERE Role = 'Admin'"
            let adminCount = checkAdmin.ExecuteScalar() :?> int64
            
            if adminCount = 0L then
                let addAdmin = conn.CreateCommand()
                addAdmin.CommandText <- """
                    INSERT INTO Users (Username, PasswordHash, Role) 
                    VALUES ('admin', 'admin123', 'Admin')
                """
                addAdmin.ExecuteNonQuery() |> ignore
                printfn "✓ Admin user created (Username: admin, Password: admin123)"
            else
                printfn "✓ Admin user already exists"
            
            // Seed sample products if empty
            let checkProducts = conn.CreateCommand()
            checkProducts.CommandText <- "SELECT COUNT(*) FROM Products"
            let productCount = checkProducts.ExecuteScalar() :?> int64
            
            if productCount = 0L then
                let seedProducts = conn.CreateCommand()
                seedProducts.CommandText <- """
                    INSERT INTO Products (Name, Description, Price, Category, Stock) VALUES
                    ('iPhone 15 Pro', 'Latest Apple smartphone with A17 chip', 999.99, 'Electronics', 25),
                    ('Samsung Galaxy S24', 'Premium Android phone with AI features', 899.99, 'Electronics', 30),
                    ('MacBook Air M3', 'Lightweight laptop with Apple M3 chip', 1299.99, 'Electronics', 15),
                    ('Sony WH-1000XM5', 'Premium noise-cancelling headphones', 349.99, 'Electronics', 40),
                    ('iPad Pro 12.9', 'Professional tablet with M2 chip', 1099.99, 'Electronics', 20),
                    ('Nike Air Max 270', 'Comfortable running shoes', 149.99, 'Clothing', 50),
                    ('Levi''s 501 Jeans', 'Classic straight fit jeans', 79.99, 'Clothing', 75),
                    ('North Face Jacket', 'Waterproof outdoor jacket', 199.99, 'Clothing', 35),
                    ('Adidas Ultraboost', 'Performance running shoes', 179.99, 'Clothing', 45),
                    ('Ray-Ban Aviator', 'Classic sunglasses', 169.99, 'Clothing', 60),
                    ('Organic Coffee Beans', 'Premium arabica coffee 1kg', 24.99, 'Food', 100),
                    ('Dark Chocolate Box', 'Assorted dark chocolates', 19.99, 'Food', 80),
                    ('Green Tea Collection', 'Japanese green tea set', 29.99, 'Food', 65),
                    ('Extra Virgin Olive Oil', 'Italian organic olive oil 750ml', 18.99, 'Food', 90),
                    ('Honey Raw Organic', 'Pure organic honey 500g', 14.99, 'Food', 70),
                    ('Clean Code', 'A Handbook of Agile Software Craftsmanship', 39.99, 'Books', 25),
                    ('The Pragmatic Programmer', 'Your Journey to Mastery', 49.99, 'Books', 20),
                    ('Domain-Driven Design', 'Tackling Complexity in Software', 59.99, 'Books', 15),
                    ('F# for Fun and Profit', 'Functional programming with F#', 44.99, 'Books', 30),
                    ('Designing Data-Intensive Apps', 'Big Ideas Behind Reliable Systems', 54.99, 'Books', 18)
                """
                seedProducts.ExecuteNonQuery() |> ignore
                printfn "✓ Sample products seeded (20 products)"
            else
                printfn "✓ Products already exist (%d products)" (int productCount)
            
            // Seed sample coupons if empty
            let checkCoupons = conn.CreateCommand()
            checkCoupons.CommandText <- "SELECT COUNT(*) FROM Coupons"
            let couponCount = checkCoupons.ExecuteScalar() :?> int64
            
            if couponCount = 0L then
                let seedCoupons = conn.CreateCommand()
                seedCoupons.CommandText <- """
                    INSERT INTO Coupons (Code, DiscountPercent, IsActive) VALUES
                    ('WELCOME10', 10, 1),
                    ('SAVE20', 20, 1),
                    ('HOLIDAY25', 25, 1)
                """
                seedCoupons.ExecuteNonQuery() |> ignore
                printfn "✓ Sample coupons seeded (3 coupons)"
            else
                printfn "✓ Coupons already exist (%d coupons)" (int couponCount)
            
            printfn "✅ Database initialization completed\n"
            
        with ex -> 
            printfn "❌ Database initialization error: %s" ex.Message
            printfn "Stack trace: %s" ex.StackTrace
            reraise()
    
    // ==================== USER OPERATIONS ====================
    
    let getUserByUsername (username: string) : User option =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, Username, PasswordHash, Role FROM Users WHERE Username = @username"
            cmd.Parameters.AddWithValue("@username", username) |> ignore
            use reader = cmd.ExecuteReader()
            if reader.Read() then
                Some {
                    Id = reader.GetInt32(0)
                    Username = reader.GetString(1)
                    PasswordHash = reader.GetString(2)
                    Role = Role.fromString (reader.GetString(3))
                }
            else None
        with ex ->
            printfn "❌ Error getting user '%s': %s" username ex.Message
            None
    
    let createUser (username: string) (password: string) (role: Role) : OperationResult<User> =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- """
                INSERT INTO Users (Username, PasswordHash, Role) 
                VALUES (@username, @password, @role);
                SELECT last_insert_rowid();
            """
            cmd.Parameters.AddWithValue("@username", username) |> ignore
            cmd.Parameters.AddWithValue("@password", password) |> ignore
            cmd.Parameters.AddWithValue("@role", Role.toString role) |> ignore
            let id = cmd.ExecuteScalar() :?> int64
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ User created: ID=%d, Username=%s" id username
            Success { Id = int id; Username = username; PasswordHash = password; Role = role }
        with ex -> 
            printfn "❌ Error creating user '%s': %s" username ex.Message
            Failure ex.Message
    
    let getAllUsers () : User list =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, Username, PasswordHash, Role FROM Users"
            use reader = cmd.ExecuteReader()
            [ while reader.Read() do
                yield {
                    Id = reader.GetInt32(0)
                    Username = reader.GetString(1)
                    PasswordHash = reader.GetString(2)
                    Role = Role.fromString (reader.GetString(3))
                }
            ]
        with ex ->
            printfn "❌ Error getting all users: %s" ex.Message
            []
    
    let deleteUser (userId: int) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- "DELETE FROM Users WHERE Id = @id"
            cmd.Parameters.AddWithValue("@id", userId) |> ignore
            let result = cmd.ExecuteNonQuery()
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ User deleted: ID=%d (%d rows affected)" userId result
            result > 0
        with ex ->
            printfn "❌ Error deleting user %d: %s" userId ex.Message
            false
    
    // ==================== PRODUCT OPERATIONS ====================
    
    let getAllProducts () : Product list =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, Name, Description, Price, Category, Stock, ImagePath FROM Products"
            use reader = cmd.ExecuteReader()
            [ while reader.Read() do
                yield {
                    Id = reader.GetInt32(0)
                    Name = reader.GetString(1)
                    Description = if reader.IsDBNull(2) then "" else reader.GetString(2)
                    Price = decimal (reader.GetDouble(3))
                    Category = Category.fromString (reader.GetString(4))
                    Stock = reader.GetInt32(5)
                    ImagePath = if reader.IsDBNull(6) then None else Some (reader.GetString(6))
                }
            ]
        with ex ->
            printfn "❌ Error getting all products: %s" ex.Message
            []
    
    let getProductById (id: int) : Product option =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, Name, Description, Price, Category, Stock, ImagePath FROM Products WHERE Id = @id"
            cmd.Parameters.AddWithValue("@id", id) |> ignore
            use reader = cmd.ExecuteReader()
            if reader.Read() then
                Some {
                    Id = reader.GetInt32(0)
                    Name = reader.GetString(1)
                    Description = if reader.IsDBNull(2) then "" else reader.GetString(2)
                    Price = decimal (reader.GetDouble(3))
                    Category = Category.fromString (reader.GetString(4))
                    Stock = reader.GetInt32(5)
                    ImagePath = if reader.IsDBNull(6) then None else Some (reader.GetString(6))
                }
            else None
        with ex ->
            printfn "❌ Error getting product %d: %s" id ex.Message
            None
    
    let addProduct (product: Product) : OperationResult<Product> =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- """
                INSERT INTO Products (Name, Description, Price, Category, Stock, ImagePath) 
                VALUES (@name, @desc, @price, @category, @stock, @image);
                SELECT last_insert_rowid();
            """
            cmd.Parameters.AddWithValue("@name", product.Name) |> ignore
            cmd.Parameters.AddWithValue("@desc", product.Description) |> ignore
            cmd.Parameters.AddWithValue("@price", float product.Price) |> ignore
            cmd.Parameters.AddWithValue("@category", Category.toString product.Category) |> ignore
            cmd.Parameters.AddWithValue("@stock", product.Stock) |> ignore
            cmd.Parameters.AddWithValue("@image", product.ImagePath |> Option.defaultValue "") |> ignore
            let id = cmd.ExecuteScalar() :?> int64
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Product added: ID=%d, Name=%s" id product.Name
            Success { product with Id = int id }
        with ex -> 
            printfn "❌ Error adding product '%s': %s" product.Name ex.Message
            Failure ex.Message
    
    let updateProduct (product: Product) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- """
                UPDATE Products SET 
                    Name = @name, Description = @desc, Price = @price, 
                    Category = @category, Stock = @stock, ImagePath = @image
                WHERE Id = @id
            """
            cmd.Parameters.AddWithValue("@id", product.Id) |> ignore
            cmd.Parameters.AddWithValue("@name", product.Name) |> ignore
            cmd.Parameters.AddWithValue("@desc", product.Description) |> ignore
            cmd.Parameters.AddWithValue("@price", float product.Price) |> ignore
            cmd.Parameters.AddWithValue("@category", Category.toString product.Category) |> ignore
            cmd.Parameters.AddWithValue("@stock", product.Stock) |> ignore
            cmd.Parameters.AddWithValue("@image", product.ImagePath |> Option.defaultValue "") |> ignore
            let result = cmd.ExecuteNonQuery()
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Product updated: ID=%d (%d rows affected)" product.Id result
            result > 0
        with ex ->
            printfn "❌ Error updating product %d: %s" product.Id ex.Message
            false
    
    let deleteProduct (id: int) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- "DELETE FROM Products WHERE Id = @id"
            cmd.Parameters.AddWithValue("@id", id) |> ignore
            let result = cmd.ExecuteNonQuery()
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Product deleted: ID=%d (%d rows affected)" id result
            result > 0
        with ex ->
            printfn "❌ Error deleting product %d: %s" id ex.Message
            false
    
    // ⭐ CRITICAL FIX: Stock update with transaction
    let updateStock (productId: int) (newStock: int) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            // First verify the product exists
            let checkCmd = conn.CreateCommand()
            checkCmd.Transaction <- transaction
            checkCmd.CommandText <- "SELECT Stock FROM Products WHERE Id = @id"
            checkCmd.Parameters.AddWithValue("@id", productId) |> ignore
            
            use reader = checkCmd.ExecuteReader()
            if not (reader.Read()) then
                printfn "❌ Product %d does not exist!" productId
                false
            else
                let oldStock = reader.GetInt32(0)
                reader.Close()
                
                // Now update
                let updateCmd = conn.CreateCommand()
                updateCmd.Transaction <- transaction
                updateCmd.CommandText <- "UPDATE Products SET Stock = @stock WHERE Id = @id"
                updateCmd.Parameters.AddWithValue("@id", productId) |> ignore
                updateCmd.Parameters.AddWithValue("@stock", newStock) |> ignore
                let result = updateCmd.ExecuteNonQuery()
                
                transaction.Commit()
                forceCheckpoint()
                
                printfn "✓ Stock updated: Product ID=%d, Old Stock=%d, New Stock=%d (%d rows affected)" 
                    productId oldStock newStock result
                result > 0
        with ex ->
            printfn "❌ Error updating stock for product %d: %s" productId ex.Message
            false
    
    // ==================== COUPON OPERATIONS ====================
    
    let getAllCoupons () : Coupon list =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, Code, DiscountPercent, ExpiryDate, IsActive FROM Coupons"
            use reader = cmd.ExecuteReader()
            [ while reader.Read() do
                yield {
                    Id = reader.GetInt32(0)
                    Code = reader.GetString(1)
                    DiscountPercent = decimal (reader.GetDouble(2))
                    ExpiryDate = 
                        if reader.IsDBNull(3) then None 
                        else Some (DateTime.Parse(reader.GetString(3)))
                    IsActive = reader.GetInt32(4) = 1
                }
            ]
        with ex ->
            printfn "❌ Error getting all coupons: %s" ex.Message
            []
    
    let getCouponByCode (code: string) : Coupon option =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, Code, DiscountPercent, ExpiryDate, IsActive FROM Coupons WHERE Code = @code"
            cmd.Parameters.AddWithValue("@code", code) |> ignore
            use reader = cmd.ExecuteReader()
            if reader.Read() then
                Some {
                    Id = reader.GetInt32(0)
                    Code = reader.GetString(1)
                    DiscountPercent = decimal (reader.GetDouble(2))
                    ExpiryDate = 
                        if reader.IsDBNull(3) then None 
                        else Some (DateTime.Parse(reader.GetString(3)))
                    IsActive = reader.GetInt32(4) = 1
                }
            else None
        with ex ->
            printfn "❌ Error getting coupon by code '%s': %s" code ex.Message
            None
    
    let addCoupon (coupon: Coupon) : OperationResult<Coupon> =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- """
                INSERT INTO Coupons (Code, DiscountPercent, ExpiryDate, IsActive) 
                VALUES (@code, @discount, @expiry, @active);
                SELECT last_insert_rowid();
            """
            cmd.Parameters.AddWithValue("@code", coupon.Code) |> ignore
            cmd.Parameters.AddWithValue("@discount", float coupon.DiscountPercent) |> ignore
            cmd.Parameters.AddWithValue("@expiry", 
                coupon.ExpiryDate |> Option.map (fun d -> d.ToString("o")) |> Option.defaultValue "") |> ignore
            cmd.Parameters.AddWithValue("@active", if coupon.IsActive then 1 else 0) |> ignore
            let id = cmd.ExecuteScalar() :?> int64
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Coupon added: ID=%d, Code=%s" id coupon.Code
            Success { coupon with Id = int id }
        with ex -> 
            printfn "❌ Error adding coupon '%s': %s" coupon.Code ex.Message
            Failure ex.Message
    
    let deleteCoupon (id: int) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- "DELETE FROM Coupons WHERE Id = @id"
            cmd.Parameters.AddWithValue("@id", id) |> ignore
            let result = cmd.ExecuteNonQuery()
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Coupon deleted: ID=%d (%d rows affected)" id result
            result > 0
        with ex ->
            printfn "❌ Error deleting coupon %d: %s" id ex.Message
            false
    
    // ==================== ORDER OPERATIONS ====================
    
    // ⭐ CRITICAL FIX: Order save with transaction
    let saveOrder (order: Order) : OperationResult<Order> =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let itemsJson = 
                order.Items 
                |> List.map (fun i -> sprintf """{"productId":%d,"quantity":%d}""" i.ProductId i.Quantity)
                |> String.concat ","
                |> sprintf "[%s]"
            
            printfn "📝 Saving order - UserId=%d, Items=%s, Total=%.2f" 
                order.UserId itemsJson (float order.Total)
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- """
                INSERT INTO Orders (UserId, ItemsJson, Total, CouponCode, Timestamp) 
                VALUES (@userId, @items, @total, @coupon, @timestamp);
                SELECT last_insert_rowid();
            """
            cmd.Parameters.AddWithValue("@userId", order.UserId) |> ignore
            cmd.Parameters.AddWithValue("@items", itemsJson) |> ignore
            cmd.Parameters.AddWithValue("@total", float order.Total) |> ignore
            cmd.Parameters.AddWithValue("@coupon", order.CouponCode |> Option.defaultValue "") |> ignore
            cmd.Parameters.AddWithValue("@timestamp", order.Timestamp.ToString("o")) |> ignore
            
            let id = cmd.ExecuteScalar() :?> int64
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Order saved: ID=%d, User=%d, Total=%.2f" id order.UserId (float order.Total)
            
            // Verify it was saved
            let verifyCmd = conn.CreateCommand()
            verifyCmd.CommandText <- "SELECT COUNT(*) FROM Orders WHERE Id = @id"
            verifyCmd.Parameters.AddWithValue("@id", id) |> ignore
            let count = verifyCmd.ExecuteScalar() :?> int64
            printfn "✓ Verification: Order ID=%d exists in database (count=%d)" id count
            
            Success { order with Id = int id }
        with ex -> 
            printfn "❌ Error saving order: %s" ex.Message
            printfn "   Stack trace: %s" ex.StackTrace
            Failure ex.Message
    
    let private parseItemsJson (json: string) : CartItem list =
        try
            if String.IsNullOrEmpty(json) || json = "[]" then []
            else
                json.Trim('[', ']').Split([|"},"|], StringSplitOptions.RemoveEmptyEntries)
                |> Array.map (fun s -> 
                    let cleaned = s.Trim().Trim('{', '}')
                    let parts = cleaned.Split(',')
                    let productId = 
                        parts |> Array.tryFind (fun p -> p.Contains("productId"))
                        |> Option.map (fun p -> p.Split(':').[1].Trim() |> int)
                        |> Option.defaultValue 0
                    let quantity = 
                        parts |> Array.tryFind (fun p -> p.Contains("quantity"))
                        |> Option.map (fun p -> p.Split(':').[1].Trim() |> int)
                        |> Option.defaultValue 1
                    { ProductId = productId; Quantity = quantity }
                )
                |> Array.filter (fun i -> i.ProductId > 0)
                |> Array.toList
        with _ -> []
    
    let getOrdersByUser (userId: int) : Order list =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, UserId, ItemsJson, Total, CouponCode, Timestamp FROM Orders WHERE UserId = @userId ORDER BY Timestamp DESC"
            cmd.Parameters.AddWithValue("@userId", userId) |> ignore
            use reader = cmd.ExecuteReader()
            [ while reader.Read() do
                let itemsJson = reader.GetString(2)
                yield {
                    Id = reader.GetInt32(0)
                    UserId = reader.GetInt32(1)
                    Items = parseItemsJson itemsJson
                    Total = decimal (reader.GetDouble(3))
                    CouponCode = if reader.IsDBNull(4) || reader.GetString(4) = "" then None else Some (reader.GetString(4))
                    Timestamp = DateTime.Parse(reader.GetString(5))
                }
            ]
        with ex ->
            printfn "❌ Error getting orders for user %d: %s" userId ex.Message
            []
    
    let getAllOrders () : Order list =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT Id, UserId, ItemsJson, Total, CouponCode, Timestamp FROM Orders ORDER BY Timestamp DESC"
            use reader = cmd.ExecuteReader()
            let orders = 
                [ while reader.Read() do
                    let itemsJson = reader.GetString(2)
                    yield {
                        Id = reader.GetInt32(0)
                        UserId = reader.GetInt32(1)
                        Items = parseItemsJson itemsJson
                        Total = decimal (reader.GetDouble(3))
                        CouponCode = if reader.IsDBNull(4) || reader.GetString(4) = "" then None else Some (reader.GetString(4))
                        Timestamp = DateTime.Parse(reader.GetString(5))
                    }
                ]
            printfn "📊 Retrieved %d total orders from database" orders.Length
            orders
        with ex ->
            printfn "❌ Error getting all orders: %s" ex.Message
            []
    
    // ==================== WISHLIST OPERATIONS ====================
    
    let addToWishlist (userId: int) (productId: int) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- "INSERT OR IGNORE INTO Wishlist (UserId, ProductId) VALUES (@userId, @productId)"
            cmd.Parameters.AddWithValue("@userId", userId) |> ignore
            cmd.Parameters.AddWithValue("@productId", productId) |> ignore
            let result = cmd.ExecuteNonQuery()
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Added to wishlist: User=%d, Product=%d (%d rows affected)" userId productId result
            result >= 0
        with ex ->
            printfn "❌ Error adding to wishlist: %s" ex.Message
            false
    
    let removeFromWishlist (userId: int) (productId: int) : bool =
        use conn = getConnection()
        try
            conn.Open()
            use transaction = conn.BeginTransaction()
            
            let cmd = conn.CreateCommand()
            cmd.Transaction <- transaction
            cmd.CommandText <- "DELETE FROM Wishlist WHERE UserId = @userId AND ProductId = @productId"
            cmd.Parameters.AddWithValue("@userId", userId) |> ignore
            cmd.Parameters.AddWithValue("@productId", productId) |> ignore
            let result = cmd.ExecuteNonQuery()
            
            transaction.Commit()
            forceCheckpoint()
            
            printfn "✓ Removed from wishlist: User=%d, Product=%d (%d rows affected)" userId productId result
            result > 0
        with ex ->
            printfn "❌ Error removing from wishlist: %s" ex.Message
            false
    
    let getWishlist (userId: int) : int list =
        use conn = getConnection()
        try
            conn.Open()
            let cmd = conn.CreateCommand()
            cmd.CommandText <- "SELECT ProductId FROM Wishlist WHERE UserId = @userId"
            cmd.Parameters.AddWithValue("@userId", userId) |> ignore
            use reader = cmd.ExecuteReader()
            [ while reader.Read() do yield reader.GetInt32(0) ]
        with ex ->
            printfn "❌ Error getting wishlist for user %d: %s" userId ex.Message
            []