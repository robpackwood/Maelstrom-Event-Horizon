using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Application.Input;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class GameScreens
{
    private void Panel(float width, float top, float height)
    {
        float left = (1280 - width) / 2, right = left + width, bottom = top + height;
        canvas.DrawRect(Screen, new Color(Dark, .60f));
        Vector2[] outline =
        [
            new(left, top), new(right - 18, top), new(right, top + 18), new(right, bottom),
            new(left + 18, bottom), new(left, bottom - 18)
        ];
        Color upper = new("0c2238f6"), lower = new("030b18f5");
        canvas.DrawPolygon(outline, [upper, upper, upper, lower, lower, lower]);
        canvas.DrawPolyline([.. outline, outline[0]], new Color(Ice, .55f), 1, true);
        canvas.DrawRect(new(left, top - 1, 58, 2), Ice);
        canvas.DrawRect(new(right - 58, bottom - 1, 58, 2), Ice);
        Line(left + 30, bottom - 80, right - 30, Rule);
    }

    private void Prompt(string heading, string detail, string left, string right, Color tint)
    {
        Panel(552, 243, 224);
        Center(heading, 311, 32, White);
        Center(detail, 355, 17, Gold);
        Text(left, 410, 435, 15, tint, true, HorizontalAlignment.Center, 230);
        Text(right, 640, 435, 15, Ice, true, HorizontalAlignment.Center, 230);
    }

    private void DrawPause(GameEngine game)
    {
        Panel(552, 243, 224);
        Center("PAUSED", 315, 42, White);
        Center($"WAVE {game.Wave:00}       /       SCORE  ${game.Score:N0}", 355, 16, Dim);
        string resume = ControlBindings.KeyName(game.Bindings[GameAction.Pause]);
        Center($"PRESS {resume} TO RESUME", 435, 16, Ice);
    }

    private void DrawSummary(GameEngine game)
    {
        Panel(580, 83, 565);
        string title = game.BonusStageFailed ? "BONUS STAGE FAILED" :
            game.IsBonusStage ? "BONUS STAGE COMPLETE" :
            game.IsBossStage ? "ALIEN BOSS DEFEATED" : $"WAVE {game.Wave:00} COMPLETE";
        Center(title, 149, 35, game.BonusStageFailed ? Warning : White);
        Line(390, 178, 890, Rule);
        if (game.BonusStageFailed) Center("ASTEROID COLLISION    /    NO DODGE BONUS", 203, 13, Warning);

        Row(game.IsBonusStage ? "DODGE EARNINGS" : "WAVE EARNINGS", $"${game.SummaryBaseCash:N0}", 236, White);
        Row("LEVEL BONUS", $"${game.SummaryLevelBonusCash:N0}", 272, Gold);
        Row("COMET CASH", $"${game.SummaryCometCash:N0}", 308, White);
        Row("MULTIPLIER", $"× {game.SummaryMultiplier}", 344, new("de9cff"));
        int bonus = (game.SummaryLevelBonusCash + game.SummaryCometCash) * game.SummaryMultiplier;
        Row("MULTIPLIED BONUS", $"${bonus:N0}", 380, Ice);

        canvas.DrawRect(new(396, 407, 488, 58), new Color(Mint, .10f));
        Text("WAVE DEPOSIT", 416, 443, 17, White, true);
        Right($"${game.SummaryDeposited:N0}", 864, 445, 24, Mint, 280);
        float fraction = game.SummaryComplete ? 1 : (float)game.SummaryDeposited / game.SummaryTotalCash;
        if (fraction > 0) canvas.DrawRect(new(396, 464, 488 * fraction, 2), Mint);
        Center($"BANK TOTAL     ${game.Score:N0}", 521, 23, Gold);

        string prompt = game.SummaryInputReady ? "PRESS ENTER TO CONTINUE" :
            game.SummaryComplete ? "STANDBY" : "COUNTING WAVE CASH";
        Center(prompt, 614, 15, Ice);

        void Row(string name, string value, int y, Color tint)
        {
            Text(name, 416, y, 16, Dim, true);
            Right(value, 864, y, 18, tint, 260);
        }
    }

    private void DrawGameOver(GameEngine game)
    {
        float time = (float)game.TotalTime;
        for (int i = 0; i < 4; i++)
        {
            float angle = time * (.12f + i * .04f) + i * 1.3f;
            canvas.DrawArc(new(640, 360), 330 + i * 57, angle, angle + 4.4f, 120, new Color(Ice, .24f), 1, true);
        }

        if (game.Mode == GameMode.NameEntry)
        {
            Panel(550, 106, 480);
            Center("GAME OVER", 188, 46, Warning);
            Center("TOP 10 SCORE", 252, 31, Ice);
            Center($"RANK {game.PendingHighScoreRank:00}     /     ${game.Score:N0}     /     WAVE {game.Wave:00}",
                298, 18, White);
            Center("ENTER PILOT NAME", 391, 14, Dim);
            Rect2 box = new(446, 410, 388, 62);
            canvas.DrawRect(box, Dark);
            canvas.DrawRect(box, Ice, false);
            string cursor = (int)(time * 2) % 2 == 0 ? "_" : " ";
            Center(game.PendingName + cursor, 450, 25, White);
            Center("ENTER    SAVE", 551, 15, Ice);
        }
        else
        {
            Panel(588, 29, 650);
            Center("GAME OVER", 99, 45, Warning);
            Center($"FINAL SCORE    ${game.Score:N0}        /        WAVE {game.Wave:00}", 144, 18, White);
            Center("TOP 10 PILOTS", 190, 18, Gold);
            DrawScores(game, 400, 224, 480, 34, true);
            Center("ENTER    RETURN TO TITLE", 645, 15, Ice);
        }

        float remaining = 1 - (float)game.GameOverOverlayAlpha;
        if (remaining > 0) canvas.DrawRect(Screen, new Color(Dark, remaining));
    }
}
