namespace SimpleStore.Views

open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open SimpleStore

/// Shared UI components
module Components =
    
    /// Create a styled button
    let styledButton (text: string) (isPrimary: bool) (onClick: unit -> unit) =
        Button.create [
            Button.content text
            Button.padding (20.0, 12.0)
            Button.cornerRadius 8.0
            Button.fontSize 14.0
            Button.fontWeight FontWeight.SemiBold
            Button.horizontalAlignment HorizontalAlignment.Stretch
            Button.horizontalContentAlignment HorizontalAlignment.Center
            Button.background (if isPrimary then Theme.accentPrimaryBrush else Theme.bgSecondaryBrush)
            Button.foreground Theme.textPrimaryBrush
            Button.onClick (fun _ -> onClick())
        ]
    
    /// Create a danger button
    let dangerButton (text: string) (onClick: unit -> unit) =
        Button.create [
            Button.content text
            Button.padding (12.0, 8.0)
            Button.cornerRadius 6.0
            Button.background Theme.accentDangerBrush
            Button.foreground Theme.textPrimaryBrush
            Button.onClick (fun _ -> onClick())
        ]
    
    /// Create a styled text input
    let styledInput (placeholder: string) (value: string) (onChanged: string -> unit) =
        TextBox.create [
            TextBox.watermark placeholder
            TextBox.text value
            TextBox.padding (12.0, 10.0)
            TextBox.cornerRadius 6.0
            TextBox.background Theme.bgSecondaryBrush
            TextBox.foreground Theme.textPrimaryBrush
            TextBox.borderBrush (SolidColorBrush(Color.Parse("#374151")))
            TextBox.onTextChanged onChanged
        ]
    
    /// Create a password input
    let passwordInput (placeholder: string) (value: string) (onChanged: string -> unit) =
        TextBox.create [
            TextBox.watermark placeholder
            TextBox.text value
            TextBox.passwordChar '●'
            TextBox.padding (12.0, 10.0)
            TextBox.cornerRadius 6.0
            TextBox.background Theme.bgSecondaryBrush
            TextBox.foreground Theme.textPrimaryBrush
            TextBox.borderBrush (SolidColorBrush(Color.Parse("#374151")))
            TextBox.onTextChanged onChanged
        ]
    
    /// Create a card container
    let card (children: IView list) =
        Border.create [
            Border.background Theme.bgCardBrush
            Border.cornerRadius 12.0
            Border.padding 20.0
            Border.borderBrush (SolidColorBrush(Color.Parse("#374151")))
            Border.borderThickness 1.0
            Border.child (
                StackPanel.create [
                    StackPanel.spacing 12.0
                    StackPanel.children children
                ]
            )
        ]
    
    /// Create a heading text
    let heading (text: string) =
        TextBlock.create [
            TextBlock.text text
            TextBlock.fontSize 28.0
            TextBlock.fontWeight FontWeight.Bold
            TextBlock.foreground Theme.textPrimaryBrush
        ]
    
    /// Create a subheading text
    let subheading (text: string) =
        TextBlock.create [
            TextBlock.text text
            TextBlock.fontSize 18.0
            TextBlock.fontWeight FontWeight.SemiBold
            TextBlock.foreground Theme.textSecondaryBrush
        ]
    
    /// Create a label text
    let label (text: string) =
        TextBlock.create [
            TextBlock.text text
            TextBlock.foreground Theme.textSecondaryBrush
        ]
    
    /// Create an error text
    let errorText (text: string) =
        TextBlock.create [
            TextBlock.text text
            TextBlock.foreground Theme.accentDangerBrush
            TextBlock.textWrapping TextWrapping.Wrap
        ]
    
    /// Create a success text
    let successText (text: string) =
        TextBlock.create [
            TextBlock.text text
            TextBlock.foreground Theme.accentSuccessBrush
        ]
    
    /// Create a price display
    let priceText (price: decimal) =
        TextBlock.create [
            TextBlock.text (Pricing.formatPrice price)
            TextBlock.fontSize 20.0
            TextBlock.fontWeight FontWeight.Bold
            TextBlock.foreground Theme.accentSuccessBrush
        ]
    
    /// Sidebar menu button
    let menuButton (icon: string) (text: string) (isActive: bool) (onClick: unit -> unit) =
        Button.create [
            Button.content (sprintf "%s  %s" icon text)
            Button.padding (16.0, 12.0)
            Button.cornerRadius 8.0
            Button.horizontalAlignment HorizontalAlignment.Stretch
            Button.horizontalContentAlignment HorizontalAlignment.Left
            Button.background (if isActive then Theme.accentPrimaryBrush else SolidColorBrush(Colors.Transparent))
            Button.foreground Theme.textPrimaryBrush
            Button.onClick (fun _ -> onClick())
        ]
