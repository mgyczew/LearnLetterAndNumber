using LetterGame.Application.Models;
using LetterGame.Application.Services;
using LetterGame.Domain.Models;

namespace LetterGame.Tests;

public sealed class SnakeGameSessionTests
{
    [Fact]
    public void Starts_moves_and_stops_without_a_view_layer()
    {
        var game = new SnakeGameSession(new Random(1));
        Assert.True(game.Start([new WordEntry("KOT", "Zwierzê", "??")]));
        Assert.Equal(3, game.State.Body.Count);
        Assert.Equal(SnakeTickResult.Moved, game.Tick());
        Assert.Equal((16, 9), game.State.Body[0]);

        game.SetDirection(-1, 0);
        Assert.Equal((1, 0), game.State.Direction);
        game.Stop();
        Assert.Equal(SnakeTickResult.NotRunning, game.Tick());
    }

    [Fact]
    public void Cannot_start_without_words_of_supported_length()
    {
        var game = new SnakeGameSession(new Random(2));

        Assert.False(game.Start([new WordEntry("OK", "S³owo", "??")]));
        Assert.False(game.State.IsRunning);
    }

    [Fact]
    public void Wraps_around_the_board_when_wall_traversal_is_enabled()
    {
        var game = new SnakeGameSession(new Random(3));
        Assert.True(game.Start([new WordEntry("KOT", "Zwierzê", "??")], wrapAtWalls: true));

        for (var move = 0; move < 15; move++)
        {
            Assert.NotEqual(SnakeTickResult.GameOver, game.Tick());
        }

        Assert.Equal((0, 9), game.State.Body[0]);
        Assert.True(game.State.WrapAtWalls);
    }

    [Fact]
    public void Ends_the_game_when_wall_traversal_is_disabled()
    {
        var game = new SnakeGameSession(new Random(6));
        Assert.True(game.Start([new WordEntry("KOT", "Zwierzê", "??")]));

        for (var move = 0; move < 14; move++)
        {
            Assert.NotEqual(SnakeTickResult.GameOver, game.Tick());
        }

        Assert.Equal(SnakeTickResult.GameOver, game.Tick());
        Assert.False(game.State.WrapAtWalls);
    }

    [Fact]
    public void Ends_the_game_when_the_snake_hits_an_obstacle()
    {
        var seed = Enumerable.Range(0, 10000).First(candidate =>
        {
            var random = new Random(candidate);
            return (random.Next(SnakeGameSession.Columns), random.Next(SnakeGameSession.Rows)) == (16, 9);
        });
        var game = new SnakeGameSession(new Random(seed));
        Assert.True(game.Start([new WordEntry("KOT", "Zwierzê", "??")], obstacleCount: 1));

        Assert.Equal((16, 9), game.State.Obstacles.Single());
        Assert.Equal(SnakeTickResult.GameOver, game.Tick());
    }

    [Fact]
    public void Places_requested_obstacles_without_overlapping_the_snake_or_food()
    {
        var game = new SnakeGameSession(new Random(4));
        Assert.True(game.Start([new WordEntry("KOT", "Zwierzê", "??")], obstacleCount: 12));

        Assert.Equal(12, game.State.Obstacles.Count);
        Assert.Empty(game.State.Obstacles.Intersect(game.State.Body));
        Assert.DoesNotContain(game.State.FoodPosition, game.State.Obstacles);
    }

    [Fact]
    public void Rejects_obstacle_counts_outside_the_supported_range()
    {
        var game = new SnakeGameSession(new Random(5));

        Assert.Throws<ArgumentOutOfRangeException>(() => game.Start([], obstacleCount: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => game.Start([], obstacleCount: SnakeGameSession.MaximumObstacleCount + 1));
    }
}
