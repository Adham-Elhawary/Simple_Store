namespace SimpleStore

open Avalonia.Media

/// Theme colors and styling constants
module Theme =
    
    // Dark theme colors
    let bgPrimary = Color.Parse("#1a1a2e")
    let bgSecondary = Color.Parse("#16213e")
    let bgCard = Color.Parse("#0f172a")
    let bgHover = Color.Parse("#1e293b")
    
    // Accent colors
    let accentPrimary = Color.Parse("#4f46e5")
    let accentHover = Color.Parse("#6366f1")
    let accentSuccess = Color.Parse("#22c55e")
    let accentDanger = Color.Parse("#ef4444")
    let accentWarning = Color.Parse("#f59e0b")
    
    // Text colors
    let textPrimary = Color.Parse("#ffffff")
    let textSecondary = Color.Parse("#d1d5db")
    let textMuted = Color.Parse("#9ca3af")
    
    // Brushes
    let bgPrimaryBrush = SolidColorBrush(bgPrimary)
    let bgSecondaryBrush = SolidColorBrush(bgSecondary)
    let bgCardBrush = SolidColorBrush(bgCard)
    let accentPrimaryBrush = SolidColorBrush(accentPrimary)
    let accentSuccessBrush = SolidColorBrush(accentSuccess)
    let accentDangerBrush = SolidColorBrush(accentDanger)
    let textPrimaryBrush = SolidColorBrush(textPrimary)
    let textSecondaryBrush = SolidColorBrush(textSecondary)
    let textMutedBrush = SolidColorBrush(textMuted)
    
    // Sizes
    let borderRadius = 8.0
    let spacing = 16.0
    let paddingSmall = 8.0
    let paddingMedium = 16.0
    let paddingLarge = 24.0
