namespace SimpleStore

/// Search and filter operations for products
module Search =
    
    /// Search products by name (case-insensitive)
    let byName (products: Product list) (searchTerm: string) : Product list =
        let term = searchTerm.ToLower()
        products |> List.filter (fun p -> p.Name.ToLower().Contains(term))
    
    /// Filter products by category
    let byCategory (products: Product list) (category: Category) : Product list =
        products |> List.filter (fun p -> p.Category = category)
    
    /// Filter products by price range
    let byPriceRange (products: Product list) (minPrice: decimal) (maxPrice: decimal) : Product list =
        products |> List.filter (fun p -> p.Price >= minPrice && p.Price <= maxPrice)
    
    /// Filter products that are in stock
    let inStockOnly (products: Product list) : Product list =
        products |> List.filter (fun p -> p.Stock > 0)
    
    /// Sort products by price (ascending)
    let sortByPriceAsc (products: Product list) : Product list =
        products |> List.sortBy (fun p -> p.Price)
    
    /// Sort products by price (descending)
    let sortByPriceDesc (products: Product list) : Product list =
        products |> List.sortByDescending (fun p -> p.Price)
    
    /// Sort products by name
    let sortByName (products: Product list) : Product list =
        products |> List.sortBy (fun p -> p.Name)
    
    /// Combined search with multiple filters
    let search (products: Product list) 
               (nameFilter: string option) 
               (categoryFilter: Category option)
               (minPrice: decimal option)
               (maxPrice: decimal option)
               (inStock: bool) : Product list =
        products
        |> (fun ps -> 
            match nameFilter with
            | Some term when term <> "" -> byName ps term
            | _ -> ps)
        |> (fun ps ->
            match categoryFilter with
            | Some cat -> byCategory ps cat
            | None -> ps)
        |> (fun ps ->
            match minPrice, maxPrice with
            | Some min, Some max -> byPriceRange ps min max
            | Some min, None -> List.filter (fun p -> p.Price >= min) ps
            | None, Some max -> List.filter (fun p -> p.Price <= max) ps
            | None, None -> ps)
        |> (fun ps -> if inStock then inStockOnly ps else ps)
