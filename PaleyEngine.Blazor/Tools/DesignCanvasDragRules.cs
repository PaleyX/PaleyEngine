using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

public static class DesignCanvasDragRules
{
    public static bool CanDropNode(
        DesignCanvas rootCanvas,
        LogicNode draggedNode,
        LogicNode? targetNode)
    {
        if (targetNode is null)
        {
            return true;
        }

        if (targetNode.Id == draggedNode.Id)
        {
            return false;
        }

        if (rootCanvas.IsDescendant(draggedNode, targetNode.Id))
        {
            return false;
        }

        return true;
    }
}