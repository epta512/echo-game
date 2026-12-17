using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class Mechanics
{
    GameManager game;
    PlayerController player;
    EnemyAI enemy;

    [UnitySetUp]
    public IEnumerator Load()
    {
        Time.timeScale = 1;
        yield return SceneManager.LoadSceneAsync("Demo");
        yield return null;
        game = GameManager.Instance;
        game.startPanel.SetActive(false);
        game.StartGame();
        player = game.player;
        enemy = EnemyAI.All.Find(e => e.IsSleeper);
    }

    [TearDown]
    public void RestoreTime() => Time.timeScale = 1;

    [Test]
    public void FootstepsAccumulateNoiseAndSneakingLetsItDecay()
    {
        player.MovePlayer(Vector2.right, false, false, 1);
        float walk = player.Noise;
        Assert.Greater(walk, 0);
        player.MovePlayer(Vector2.right, false, true, 1);
        Assert.Greater(player.Noise, 2 * walk);
        float run = player.Noise;
        player.MovePlayer(Vector2.right, true, false, 1);
        Assert.Less(player.Noise, run);
    }

    [UnityTest]
    public IEnumerator HearingDependsOnDistance()
    {
        player.AddNoise(80);
        yield return null;
        Assert.AreEqual(EnemyAI.State.Sleep, enemy.state);
        enemy.GetComponent<Rigidbody2D>().position = player.transform.position + Vector3.right;
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreEqual(EnemyAI.State.Listen, enemy.state);
    }

    [Test]
    public void FireSpendsOneRoundAndMakesNoise()
    {
        var gun = player.GetComponent<FlareGun>();
        int before = gun.ammo;
        gun.TryFire(Vector2.right);
        gun.TryFire(Vector2.right);
        Assert.AreEqual(gun.shotNoise, player.Noise);
        Assert.AreEqual(before - 1, gun.ammo);
        Assert.IsNotNull(Object.FindObjectOfType<Flare>());
    }

    [UnityTest]
    public IEnumerator StunBlocksHearing()
    {
        enemy.GetComponent<Rigidbody2D>().position = player.transform.position + Vector3.right;
        player.AddNoise(100);
        enemy.Stun(5);
        yield return new WaitForSeconds(1.3f);
        Assert.IsTrue(enemy.IsStunned);
        Assert.IsFalse(enemy.IsHuntingPlayer);
        Assert.Zero(game.wakeups);
    }

    [UnityTest]
    public IEnumerator ReadingFreezesLevelAndCountsOnlyOnce()
    {
        var story = StoryDirector.Instance;
        var ui = game.GetComponent<DialogueUI>();
        var paper = Object.FindObjectOfType<StoryNote>();
        Assert.AreEqual(3, story.NotesTotal);
        story.OpenNote(paper);
        float air = game.Air;
        yield return null;
        Assert.IsTrue(ui.NoteOpen);
        Assert.IsFalse(player.canMove);
        Assert.AreEqual(air, game.Air);
        story.CloseNote();
        Assert.IsFalse(ui.NoteOpen);
        Assert.IsTrue(player.canMove);
        Assert.AreEqual(1f, Time.timeScale);
        yield return null;
        story.OpenNote(paper);
        Assert.AreEqual(1, story.NotesRead);
        story.CloseNote();
    }

    [UnityTest]
    public IEnumerator PausePreventsCrateAndShot()
    {
        var crate = GameObject.Find("Crate_1").GetComponent<Crate>();
        player.GetComponent<Rigidbody2D>().position = crate.transform.position;
        yield return new WaitForFixedUpdate();
        yield return null;
        game.SetPause(true);
        var gun = player.GetComponent<FlareGun>();
        float air = game.Air;
        crate.Open();
        gun.TryFire(Vector2.right);
        Assert.Zero(gun.Shots);
        Assert.AreEqual(air, game.Air);
        game.SetPause(false);
        crate.Open();
        Assert.AreEqual(air + crate.airBonus, game.Air, 0.01f);
    }

    [UnityTest]
    public IEnumerator FlareStunsAndBecomesALure()
    {
        enemy.GetComponent<Rigidbody2D>().position = player.transform.position + 2 * Vector3.right;
        yield return new WaitForFixedUpdate();
        player.GetComponent<FlareGun>().TryFire(Vector2.right);
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(enemy.IsStunned);
        Assert.IsNotNull(NoiseEmitter.Nearest(enemy.transform.position));
    }

    [UnityTest]
    public IEnumerator PickupIsConsumedOnceAndRespectsCapacity()
    {
        var gun = player.GetComponent<FlareGun>();
        var pickup = Object.FindObjectOfType<AmmoPickup>();
        player.GetComponent<Rigidbody2D>().position = pickup.transform.position;
        yield return new WaitForSeconds(0.15f);
        Assert.IsTrue(pickup == null);
        Assert.AreEqual(FlareGun.Capacity, gun.ammo);
        Assert.IsFalse(gun.Collect());
    }

    [UnityTest]
    public IEnumerator LevelScenesHaveExpectedAirAndGuards()
    {
        foreach (var scene in new[] { "Tunnel", "Depot" })
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            game = GameManager.Instance;
            Assert.AreEqual(scene == "Tunnel" ? 48 : 62, game.Air);
            Assert.AreEqual(scene == "Tunnel" ? 5 : 8, EnemyAI.All.Count);
            Assert.AreEqual(3, StoryDirector.Instance.NotesTotal);
            Assert.AreEqual(scene == "Depot", Object.FindObjectOfType<DepotGate>() != null);
            game.StartGame();
            game.DamagePlayer();
            game.DamagePlayer();
            game.DamagePlayer();
            Assert.IsTrue(game.endPanel.activeSelf);
            Assert.IsFalse(game.IsPlaying);
            Assert.AreEqual("Тебя услышали", game.endTitle.text);
        }
    }

    [UnityTest]
    public IEnumerator SkipReturnsCameraAndControl()
    {
        player.canMove = false;
        bool done = false;
        StoryDirector.Instance.PlayIntro(() => { game.StartGame(); done = true; });
        game.GetComponent<DialogueUI>().Skip = true;
        float deadline = Time.realtimeSinceStartup + 3;
        while (!done && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(done);
        Assert.IsTrue(player.canMove);
        Assert.AreSame(player.transform, game.cameraFollow.target);
    }

    [Test]
    public void SettingsCoverPauseAndReturnToIt()
    {
        game.SetPause(true);
        var menu = game.GetComponent<EchoMenu>();
        menu.ShowSettings();
        var backdrop = GameObject.Find("Canvas/Настройки").GetComponent<UnityEngine.UI.Image>();
        Assert.AreEqual(1f, backdrop.color.a);
        menu.CloseSettings();
        Assert.IsTrue(game.IsPaused);
        Assert.IsFalse(menu.ShowingSettings);
        game.SetPause(false);
        Assert.IsTrue(game.IsPlaying);
    }
}
