namespace SimpleStore

/// Product catalog using Map for fast lookups
module Catalog =
    
    /// Load all products into a Map
    let loadCatalog () : Map<int, Product> =
        Database.getAllProducts()
        |> List.map (fun p -> p.Id, p)
        |> Map.ofList
    
    /// Get product by ID from catalog
    let getProduct (catalog: Map<int, Product>) (id: int) : Product option =
        Map.tryFind id catalog
    
    /// Get all products as list
    let getAllProducts (catalog: Map<int, Product>) : Product list =
        catalog |> Map.toList |> List.map snd
    
    /// Update stock in catalog (returns new catalog)
    let updateStock (catalog: Map<int, Product>) (productId: int) (newStock: int) : Map<int, Product> =
        match Map.tryFind productId catalog with
        | Some product -> 
            let updated = { product with Stock = newStock }
            Map.add productId updated catalog
        | None -> catalog
    
    /// Add product to catalog (returns new catalog)
    let addProduct (catalog: Map<int, Product>) (product: Product) : Map<int, Product> =
        Map.add product.Id product catalog
    
    /// Remove product from catalog (returns new catalog)
    let removeProduct (catalog: Map<int, Product>) (productId: int) : Map<int, Product> =
        Map.remove productId catalog
    
    /// Check if product is in stock
    let isInStock (catalog: Map<int, Product>) (productId: int) : bool =
        match Map.tryFind productId catalog with
        | Some product -> product.Stock > 0
        | None -> false
    
    /// Get products by category
    let getByCategory (catalog: Map<int, Product>) (category: Category) : Product list =
        catalog 
        |> Map.toList 
        |> List.map snd
        |> List.filter (fun p -> p.Category = category)
