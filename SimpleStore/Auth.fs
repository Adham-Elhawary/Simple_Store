namespace SimpleStore

/// Authentication operations
module Auth =
    
    /// Validate user login
    let login (username: string) (password: string) : User option =
        match Database.getUserByUsername username with
        | Some user when user.PasswordHash = password -> Some user
        | _ -> None
    
    /// Register a new user (customers only)
    let register (username: string) (password: string) : OperationResult<User> =
        if String.length username < 3 then
            Failure "Username must be at least 3 characters"
        elif String.length password < 4 then
            Failure "Password must be at least 4 characters"
        else
            Database.createUser username password Customer
    
    /// Check if user is admin
    let isAdmin (user: User) : bool =
        user.Role = Admin
    
    /// Check if user is customer
    let isCustomer (user: User) : bool =
        user.Role = Customer
