using System.Text;
using PaleyEngine.Blazor.Models;

namespace PaleyEngine.Blazor.Tools;

public static class DesignCanvasDebugTool
{
    public static string ToDebugString(
        DesignCanvas canvas)
    {
        var builder =
            new StringBuilder();

        AppendCanvas(
            builder,
            canvas,
            0,
            "ROOT");

        return builder.ToString();

        static void AppendCanvas(
            StringBuilder builder,
            DesignCanvas canvas,
            int level,
            string name)
        {
            var indent =
                new string(
                    ' ',
                    level * 4);

            builder.AppendLine($"{indent}{name}");

            foreach (var attribute in canvas.Attributes)
            {
                builder.AppendLine(
                    $"{indent}    @{attribute.Name}");
            }

            foreach (var node in canvas.LogicNodes)
            {
                AppendCanvas(
                    builder,
                    node.Canvas,
                    level + 1,
                    node.Type);
            }
        }
    }
}