namespace SimpleStore.Views

open System
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout
open Avalonia.Media
open SimpleStore

/// Login view using Elmish pattern
module LoginView =
    
    type State = {
        Username: string
        Password: string
        IsRegistering: bool
        ErrorMessage: string
        LoggedInUser: User option
    }
    
    let init = {
        Username = ""
        Password = ""
        IsRegistering = false
        ErrorMessage = ""
        LoggedInUser = None
    }
    
    type Msg =
        | SetUsername of string
        | SetPassword of string
        | ToggleMode
        | Submit
        | SetError of string
        | LoginSuccess of User
    
    let update (msg: Msg) (state: State) : State =
        match msg with
        | SetUsername u -> { state with Username = u; ErrorMessage = "" }
        | SetPassword p -> { state with Password = p; ErrorMessage = "" }
        | ToggleMode -> { state with IsRegistering = not state.IsRegistering; ErrorMessage = "" }
        | SetError e -> { state with ErrorMessage = e }
        | LoginSuccess user -> { state with LoggedInUser = Some user }
        | Submit ->
            if String.IsNullOrWhiteSpace(state.Username) then
                { state with ErrorMessage = "Please enter username" }
            elif String.IsNullOrWhiteSpace(state.Password) then
                { state with ErrorMessage = "Please enter password" }
            elif state.IsRegistering then
                match Auth.register state.Username state.Password with
                | Success user -> { state with LoggedInUser = Some user }
                | Failure msg -> { state with ErrorMessage = msg }
            else
                match Auth.login state.Username state.Password with
                | Some user -> { state with LoggedInUser = Some user }
                | None -> { state with ErrorMessage = "Invalid username or password" }
    
    let view (state: State) (dispatch: Msg -> unit) =
        Grid.create [
            Grid.background Theme.bgPrimaryBrush
            Grid.children [
                // Centered login card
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
                                // Logo
                                TextBlock.create [
                                    TextBlock.text "🛒"
                                    TextBlock.fontSize 64.0
                                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                                ]
                                
                                // Title
                                TextBlock.create [
                                    TextBlock.text "Simple Store"
                                    TextBlock.fontSize 32.0
                                    TextBlock.fontWeight FontWeight.Bold
                                    TextBlock.foreground Theme.textPrimaryBrush
                                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                                ]
                                
                                // Subtitle
                                TextBlock.create [
                                    TextBlock.text (if state.IsRegistering then "Create an account" else "Welcome back!")
                                    TextBlock.fontSize 16.0
                                    TextBlock.foreground Theme.textMutedBrush
                                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                                    TextBlock.margin (0.0, 0.0, 0.0, 16.0)
                                ]
                                
                                // Username input
                                StackPanel.create [
                                    StackPanel.spacing 6.0
                                    StackPanel.children [
                                        Components.label "Username"
                                        Components.styledInput "Enter username" state.Username (SetUsername >> dispatch)
                                    ]
                                ]
                                
                                // Password input
                                StackPanel.create [
                                    StackPanel.spacing 6.0
                                    StackPanel.children [
                                        Components.label "Password"
                                        Components.passwordInput "Enter password" state.Password (SetPassword >> dispatch)
                                    ]
                                ]
                                
                                // Error message
                                if not (String.IsNullOrEmpty(state.ErrorMessage)) then
                                    Components.errorText state.ErrorMessage
                                
                                // Submit button
                                Components.styledButton 
                                    (if state.IsRegistering then "Create Account" else "Sign In") 
                                    true 
                                    (fun () -> dispatch Submit)
                                
                                // Toggle mode
                                Button.create [
                                    Button.content (
                                        if state.IsRegistering then "Already have an account? Sign in"
                                        else "Don't have an account? Register"
                                    )
                                    Button.background (SolidColorBrush(Colors.Transparent))
                                    Button.foreground Theme.textMutedBrush
                                    Button.horizontalAlignment HorizontalAlignment.Center
                                    Button.onClick (fun _ -> dispatch ToggleMode)
                                ]
                            ]
                        ]
                    )
                ]
            ]
        ]
