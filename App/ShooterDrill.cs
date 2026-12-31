using BDuong;

namespace BDuongStacks;

internal partial class Overlay
{
    TouchEngine.CombatDrill? exercise;
    string[] prompts = [];
    long drillStarted;
    internal DrillStep? CurrentStep
    {
        get { lock (surface.InputGate) return exercise?.Step; }
    }

    internal void ToggleDrill()
    {
        lock (surface.InputGate)
        {
            if (exercise != null) { exercise = null; Notify("Đã dừng bài tập."); return; }
            if (!HasInputFocus || surface.Editing || surface.Typing || response != null) return;
            var map = surface.Map;
            if (!map.Has("WASD") || !map.Has("Look") || !surface.Engine.CameraArea.Usable ||
                !map.Nodes.Exists(b => b.Key == map.FireButton && b is { Fire: true, Layer: 0, Disabled: false }))
            { Notify("Chọn Tối ưu FPS + hai nút chuột ở Hình và tiếng trước khi tập."); return; }
            if (!surface.GameMode)
            {
                ToggleGame();
                if (!surface.Locked) return;
            }
            // Ctrl or Shift may itself be mapped. Let the player release the
            // shortcut normally without mistaking that contact for a drill step.
            if (surface.Engine.Steering || surface.Engine.HoldingFire(map.FireButton))
            { Notify("Nhả hết phím và nút chuột trước khi tập."); return; }
            var pad = map.Pad;
            string trigger = map.FireButton == "Mouse1" ? "chuột trái" : "chuột phải";
            bool scoped = map.Fps.PairedMouse;
            string scope = map.FireButton == "Mouse1" ? "chuột phải" : "chuột trái";
            prompts = scoped ?
            [
                $"1/8   Giữ {pad[0]} + {pad[3]} để chạy chéo trong khu luyện tập.",
                $"2/8   Giữ {trigger} để bắn, tiếp tục chạy chéo.",
                $"3/8   Giữ thêm {scope} để ngắm.",
                "4/8   Giữ cả hai nút chuột và lia tâm.",
                $"5/8   Tiếp tục lia, giữ hai nút chuột và {pad[0]}, đổi {pad[3]} sang {pad[1]}.",
                $"6/8   Nhả {scope} để thoát ngắm, vẫn giữ bắn và {pad[0]}.",
                $"7/8   Nhả {trigger}, vẫn giữ {pad[0]}.",
                "8/8   Nhả toàn bộ phím và nút chuột."
            ] :
            [
                $"1/6   Giữ {pad[0]} + {pad[3]} để chạy chéo. Tập trong khu luyện tập của game.",
                $"2/6   Vẫn giữ {pad[0]} + {pad[3]}, nhấn và giữ {trigger}.",
                "3/6   Giữ nguyên và di chuột để lia tâm.",
                $"4/6   Giữ {pad[0]} và {trigger}. Đổi {pad[3]} sang {pad[1]} rồi tiếp tục lia.",
                $"5/6   Nhả {trigger}, vẫn giữ {pad[0]}.",
                "6/6   Nhả toàn bộ phím và nút chuột."
            ];
            exercise = new(surface.Engine, scoped);
            drillStarted = Environment.TickCount64;
            detailed = true; hidden = metricsHidden = false; rail.SetMetricsHidden(false); until = DateTime.MinValue;
        }
    }

    void CancelDrill()
    {
        lock (surface.InputGate) exercise = null;
    }

    string? DrillPrompt(bool visible)
    {
        if (exercise == null) return null;
        lock (surface.InputGate)
        {
            if (!visible || !surface.GameMode || !exercise.Matches(surface.Engine)) { exercise = null; return null; }
            if (exercise.Finished || Environment.TickCount64 - drillStarted > 120000)
            {
                Notify((exercise.Step switch
                {
                    DrillStep.Complete when prompts.Length == 8 => "Đạt 8/8 trên PC · Giữ cần, bắn, ngắm và lia qua hai hướng, đã nhả sạch.",
                    DrillStep.Complete => "Đạt 6/6 trên PC · Cần và bắn liên tục khi đổi hướng, đã nhả hết điểm chạm.",
                    DrillStep.Interrupted => $"Bước {exercise.PromptIndex + 1}/{prompts.Length} · {exercise.Reason}.",
                    _ => "Hết 2 phút tập. Nhấn Ctrl + Shift + G để thử lại."
                }) + "\n" + exercise.Diagnostics());
                exercise = null;
                return null;
            }
            return prompts[exercise.PromptIndex];
        }
    }
}
