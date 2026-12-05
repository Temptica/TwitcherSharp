using Chickensoft.GoDotTest;
using Godot;
using Shouldly;
using TwitcherSharp.EventSub;

namespace TwitcherSharp.GoDotTests.Tests;

/// <summary>
/// Signals of twitcher's eventsub reach the C# wrapper, so C# code can tell when a subscription failed or a session
/// got replaced.
/// </summary>
public class EventSubSignalTest(Node testScene) : TestClass(testScene)
{
    private const string EventSubPath = "res://addons/twitcher/eventsub/twitch_eventsub.gd";
    private const string DefinitionPath = "res://addons/twitcher/eventsub/twitch_eventsub_definition.gd";
    private const string ConfigPath = "res://addons/twitcher/eventsub/twitch_eventsub_config.gd";

    private GodotObject _node = null!;
    private TwitchEventSub _eventSub = null!;

    [Setup]
    public void Setup()
    {
        using var script = GD.Load<GDScript>(EventSubPath);
        _node = script.New().AsGodotObject();
        _eventSub = TwitchEventSub.FromObject(_node)!;
    }

    [Cleanup]
    public void Cleanup()
    {
        _eventSub.FreeInstance();
        _node.Free();
    }

    [Test]
    public void SubscriptionFailedArrivesWithConfigAndReason()
    {
        TwitchEventSubConfig? failed = null;
        string? reason = null;
        _eventSub.SubscriptionFailed += (subscription, text) => (failed, reason) = (subscription, text);
        using var config = CreateFollowConfig();

        _node.EmitSignal("subscription_failed", config, "Missing scope");

        failed.ShouldNotBeNull().Type.ShouldBe(TwitchEventSubDefinitionType.ChannelFollow);
        reason.ShouldBe("Missing scope");
    }

    [Test]
    public void SubscriptionCreatedArrivesWithConfig()
    {
        TwitchEventSubConfig? created = null;
        _eventSub.SubscriptionCreated += subscription => created = subscription;
        using var config = CreateFollowConfig();

        _node.EmitSignal("subscription_created", config);

        created.ShouldNotBeNull().Type.ShouldBe(TwitchEventSubDefinitionType.ChannelFollow);
    }

    [Test]
    public void SessionIdReceivedArrives()
    {
        string? sessionId = null;
        _eventSub.SessionIdReceived += id => sessionId = id;

        _node.EmitSignal("session_id_received", "session-2");

        sessionId.ShouldBe("session-2");
    }

    [Test]
    public void EventsRevokedArrives()
    {
        (string Type, string Status)? revoked = null;
        _eventSub.EventsRevoked += (type, status) => revoked = (type, status);

        _node.EmitSignal("events_revoked", new StringName("channel.follow"), "authorization_revoked");

        revoked.ShouldBe(("channel.follow", "authorization_revoked"));
    }

    private static GodotObject CreateFollowConfig()
    {
        using var definitions = GD.Load<GDScript>(DefinitionPath);
        using var follow = definitions.Get("CHANNEL_FOLLOW");
        using var configs = GD.Load<GDScript>(ConfigPath);
        using var conditions = new Godot.Collections.Dictionary { ["broadcaster_user_id"] = "1001" };
        return configs.Call("create", follow, conditions).AsGodotObject();
    }
}
