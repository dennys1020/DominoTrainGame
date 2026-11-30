using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using DominoTrainGame.Client.Models.Contracts;

namespace DominoTrainGame.Client.View.Behaviors;

public static class TileDragDropBehavior
{
    private const string TileIdFormat = "DominoTrainGame.TileId";
    private const string IsTileSourcePropertyName = "IsTileSource";
    private const string DropTileCommandPropertyName = "DropTileCommand";
    private const string IsDropAllowedPropertyName = "IsDropAllowed";
    private const string IsDragOverPropertyName = "IsDragOver";

    public static readonly DependencyProperty IsTileSourceProperty;
    public static readonly DependencyProperty DropTileCommandProperty;
    public static readonly DependencyProperty IsDropAllowedProperty;
    public static readonly DependencyProperty IsDragOverProperty;

    static TileDragDropBehavior()
    {
        IsTileSourceProperty = DependencyProperty.RegisterAttached(
            IsTileSourcePropertyName,
            typeof(bool),
            typeof(TileDragDropBehavior),
            new PropertyMetadata(false, OnIsTileSourceChanged));
        DropTileCommandProperty = DependencyProperty.RegisterAttached(
            DropTileCommandPropertyName,
            typeof(ICommand),
            typeof(TileDragDropBehavior),
            new PropertyMetadata(null, OnDropTileCommandChanged));
        IsDropAllowedProperty = DependencyProperty.RegisterAttached(
            IsDropAllowedPropertyName,
            typeof(bool),
            typeof(TileDragDropBehavior),
            new PropertyMetadata(false));
        IsDragOverProperty = DependencyProperty.RegisterAttached(
            IsDragOverPropertyName,
            typeof(bool),
            typeof(TileDragDropBehavior),
            new PropertyMetadata(false));
    }

    public static bool GetIsTileSource(DependencyObject target)
    {
        bool isTileSource = (bool)target.GetValue(IsTileSourceProperty);
        return isTileSource;
    }

    public static void SetIsTileSource(DependencyObject target, bool value)
    {
        target.SetValue(IsTileSourceProperty, value);
    }

    public static ICommand GetDropTileCommand(DependencyObject target)
    {
        ICommand dropTileCommand = (ICommand)target.GetValue(DropTileCommandProperty);
        return dropTileCommand;
    }

    public static void SetDropTileCommand(DependencyObject target, ICommand value)
    {
        target.SetValue(DropTileCommandProperty, value);
    }

    public static bool GetIsDropAllowed(DependencyObject target)
    {
        bool isDropAllowed = (bool)target.GetValue(IsDropAllowedProperty);
        return isDropAllowed;
    }

    public static void SetIsDropAllowed(DependencyObject target, bool value)
    {
        target.SetValue(IsDropAllowedProperty, value);
    }

    public static bool GetIsDragOver(DependencyObject target)
    {
        bool isDragOver = (bool)target.GetValue(IsDragOverProperty);
        return isDragOver;
    }

    public static void SetIsDragOver(DependencyObject target, bool value)
    {
        target.SetValue(IsDragOverProperty, value);
    }

    private static void OnIsTileSourceChanged(
        DependencyObject tileObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        if (tileObject is UIElement tileElement)
        {
            bool isTileSource = (bool)eventArgs.NewValue;

            tileElement.MouseMove -= OnTileMouseMove;

            if (isTileSource)
            {
                tileElement.MouseMove += OnTileMouseMove;
            }
        }
    }

    private static void OnDropTileCommandChanged(
        DependencyObject trainObject,
        DependencyPropertyChangedEventArgs eventArgs)
    {
        if (trainObject is UIElement train)
        {
            bool hasCommand = eventArgs.NewValue is ICommand;

            train.DragEnter -= OnTrainDragOver;
            train.DragOver -= OnTrainDragOver;
            train.DragLeave -= OnTrainDragLeave;
            train.Drop -= OnTrainDrop;
            train.AllowDrop = hasCommand;

            if (hasCommand)
            {
                train.DragEnter += OnTrainDragOver;
                train.DragOver += OnTrainDragOver;
                train.DragLeave += OnTrainDragLeave;
                train.Drop += OnTrainDrop;
            }
        }
    }

    private static void OnTileMouseMove(object hoveredTile, MouseEventArgs eventArgs)
    {
        FrameworkElement tileElement = (FrameworkElement)hoveredTile;
        bool isDragging = eventArgs.LeftButton == MouseButtonState.Pressed && tileElement.DataContext is TileSummary;

        if (isDragging)
        {
            TileSummary tile = (TileSummary)tileElement.DataContext;
            DataObject draggedTile = new DataObject(TileIdFormat, tile.TileId);

            DragTile(tileElement, draggedTile);
        }
    }

    private static void DragTile(FrameworkElement tileElement, DataObject draggedTile)
    {
        UIElement dragSurface = FindDragSurface(tileElement);
        AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(dragSurface);
        bool canShowDraggedTile = adornerLayer != null;
        Point grabPoint = Mouse.GetPosition(dragSurface);
        TileDragAdorner draggedTileAdorner = new TileDragAdorner(dragSurface, tileElement, grabPoint);

        if (canShowDraggedTile)
        {
            draggedTileAdorner.Show(adornerLayer);
        }

        try
        {
            DragDrop.DoDragDrop(tileElement, draggedTile, DragDropEffects.Move);
        }
        finally
        {
            if (canShowDraggedTile)
            {
                draggedTileAdorner.Hide(adornerLayer);
            }
        }
    }

    private static UIElement FindDragSurface(FrameworkElement tileElement)
    {
        Window window = Window.GetWindow(tileElement);
        UIElement dragSurface = tileElement;

        if (window != null && window.Content is UIElement windowContent)
        {
            dragSurface = windowContent;
        }

        return dragSurface;
    }

    private static void OnTrainDragOver(object targetTrain, DragEventArgs eventArgs)
    {
        DependencyObject train = (DependencyObject)targetTrain;
        bool canDrop = CanAcceptTile(train, eventArgs.Data);

        eventArgs.Effects = canDrop ? DragDropEffects.Move : DragDropEffects.None;
        SetIsDragOver(train, canDrop);
        eventArgs.Handled = true;
    }

    private static void OnTrainDragLeave(object leftTrain, DragEventArgs eventArgs)
    {
        SetIsDragOver((DependencyObject)leftTrain, false);
    }

    private static void OnTrainDrop(object targetTrain, DragEventArgs eventArgs)
    {
        DependencyObject train = (DependencyObject)targetTrain;
        ICommand dropTileCommand = GetDropTileCommand(train);
        object tileId = eventArgs.Data.GetData(TileIdFormat);
        bool canDrop = CanAcceptTile(train, eventArgs.Data) && dropTileCommand.CanExecute(tileId);

        SetIsDragOver(train, false);

        if (canDrop)
        {
            dropTileCommand.Execute(tileId);
        }

        eventArgs.Handled = true;
    }

    private static bool CanAcceptTile(DependencyObject train, IDataObject draggedData)
    {
        bool hasTile = draggedData.GetDataPresent(TileIdFormat);
        bool canAccept = hasTile && GetIsDropAllowed(train);
        return canAccept;
    }
}
