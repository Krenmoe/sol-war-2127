using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SolWar.Core;
using SolWar.Game.Rendering;
using SolWar.Game.Ui;

namespace SolWar.Game;

public sealed class SolWarGame : Microsoft.Xna.Framework.Game
{
    public const int VirtualW = 1920;
    public const int VirtualH = 1080;

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private DrawUtil _draw = null!;
    private Starfield _stars = null!;
    private RenderTarget2D? _sceneRt;
    private RenderTarget2D? _bloomRt;

    private GameEngine _engine = new(new SeededRng(Environment.TickCount));
    private Screen _screen = Screen.Menu;
    private MouseState _mouse;
    private MouseState _prevMouse;
    private KeyboardState _keys;
    private KeyboardState _prevKeys;
    private Point _vmouse;
    private float _time;
    private string? _selectedRegion;
    private Guid? _dragUnit;
    private Vector2 _dragPos;
    private readonly HashSet<Guid> _selectedUnits = [];
    private UnitTypeId _buildPick = UnitTypeId.IronLegion;
    private string _toast = "";
    private float _toastTime;
    private int _codexScroll;
    private BattleFx _fx = new();
    private readonly Random _fxRng = new(2127);
    private float _battleAnim;
    private bool _battleAnimating;
    private int _battleSpeed = 1;
    private readonly Dictionary<Guid, Vector2> _battlePos = [];
    private string _saveNote = "";

    private readonly Button _btnSp = new() { Label = "Single Player vs AI", Bounds = new Rectangle(760, 430, 400, 52) };
    private readonly Button _btnHs = new() { Label = "Hotseat Two-Player", Bounds = new Rectangle(760, 496, 400, 52) };
    private readonly Button _btnLoad = new() { Label = "Load Campaign", Bounds = new Rectangle(760, 562, 400, 52) };
    private readonly Button _btnCodex = new() { Label = "Codex", Bounds = new Rectangle(760, 628, 400, 52) };
    private readonly Button _btnQuit = new() { Label = "Quit", Bounds = new Rectangle(760, 694, 400, 52) };
    private readonly Button _btnEnd = new() { Label = "End Phase", Bounds = new Rectangle(1680, 20, 210, 44), Accent = new Color(90, 200, 140) };
    private readonly Button _btnMenu = new() { Label = "Menu", Bounds = new Rectangle(20, 20, 110, 44) };
    private readonly Button _btnSave = new() { Label = "Save", Bounds = new Rectangle(140, 20, 110, 44) };
    private readonly Button _btnFight = new() { Label = "Resolve Round", Bounds = new Rectangle(40, 980, 200, 48) };
    private readonly Button _btnAutoCas = new() { Label = "Auto Casualties", Bounds = new Rectangle(260, 980, 200, 48) };
    private readonly Button _btnRetreat = new() { Label = "Retreat", Bounds = new Rectangle(480, 980, 160, 48), Accent = new Color(220, 90, 80) };
    private readonly Button _btnSkip = new() { Label = "Skip Battle", Bounds = new Rectangle(660, 980, 160, 48) };
    private readonly Button _btnSpeed = new() { Label = "Speed x1", Bounds = new Rectangle(840, 980, 140, 48) };
    private readonly Button _btnBack = new() { Label = "Back", Bounds = new Rectangle(40, 40, 140, 44) };

    public SolWarGame()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        _graphics.PreferredBackBufferWidth = VirtualW;
        _graphics.PreferredBackBufferHeight = VirtualH;
        _graphics.SynchronizeWithVerticalRetrace = true;
    }

    protected override void Initialize()
    {
        Window.Title = "Sol War 2127";
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        var font = Content.Load<SpriteFont>("Fonts/Ui");
        var bold = Content.Load<SpriteFont>("Fonts/UiBold");
        var title = Content.Load<SpriteFont>("Fonts/Title");
        _draw = new DrawUtil(GraphicsDevice, _spriteBatch, font, bold, title);
        _stars = new Starfield();
        RecreateTargets();
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        _toastTime = Math.Max(0, _toastTime - dt);
        _stars.Update(dt);
        _prevMouse = _mouse;
        _mouse = Mouse.GetState();
        _prevKeys = _keys;
        _keys = Keyboard.GetState();
        _vmouse = ToVirtual(_mouse.Position);

        if (_keys.IsKeyDown(Keys.Escape) && _prevKeys.IsKeyUp(Keys.Escape))
        {
            if (_screen is Screen.Codex or Screen.Battle)
            {
                _screen = _screen == Screen.Battle ? Screen.Map : Screen.Menu;
            }
            else if (_screen == Screen.Map)
            {
                _screen = Screen.Menu;
            }
            else
            {
                Exit();
            }
        }

        switch (_screen)
        {
            case Screen.Menu:
                UpdateMenu();
                break;
            case Screen.Codex:
                UpdateCodex();
                break;
            case Screen.Map:
                UpdateMap(dt);
                break;
            case Screen.Battle:
                UpdateBattle(dt);
                break;
            case Screen.Victory:
                UpdateVictory();
                break;
        }

        if (_engine.State.Victor is not null && _screen is Screen.Map or Screen.Battle)
        {
            _screen = Screen.Victory;
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        RecreateTargets();
        GraphicsDevice.SetRenderTarget(_sceneRt);
        GraphicsDevice.Clear(new Color(4, 6, 16));
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
        var shake = Vector2.Zero;
        if (_screen == Screen.Battle && _fx.Shake > 0)
        {
            shake = new Vector2(MathF.Sin(_time * 40) * _fx.Shake, MathF.Cos(_time * 33) * _fx.Shake);
        }

        _stars.Draw(_draw, VirtualW, VirtualH, shake * 0.05f);
        switch (_screen)
        {
            case Screen.Menu:
                DrawMenu();
                break;
            case Screen.Codex:
                DrawCodex();
                break;
            case Screen.Map:
                DrawMap();
                break;
            case Screen.Battle:
                DrawBattle(shake);
                break;
            case Screen.Victory:
                DrawVictory();
                break;
        }

        if (_toastTime > 0)
        {
            _draw.Fill(560, 86, 800, 36, new Color(10, 12, 20, 220));
            _draw.TextCentered(_toast, new Rectangle(560, 86, 800, 36), Color.White);
        }

        _spriteBatch.End();

        GraphicsDevice.SetRenderTarget(_bloomRt);
        GraphicsDevice.Clear(Color.Transparent);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
        _spriteBatch.Draw(_sceneRt, Vector2.Zero, Color.White);
        _spriteBatch.End();

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var dest = Letterbox();
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
        _spriteBatch.Draw(_sceneRt, dest, Color.White);
        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
        _spriteBatch.Draw(_bloomRt, dest, Color.White * 0.55f);
        _spriteBatch.Draw(_bloomRt, new Rectangle(dest.X - 2, dest.Y, dest.Width, dest.Height), Color.White * 0.18f);
        _spriteBatch.Draw(_bloomRt, new Rectangle(dest.X + 2, dest.Y, dest.Width, dest.Height), Color.White * 0.18f);
        _spriteBatch.End();
        base.Draw(gameTime);
    }

    private void UpdateMenu()
    {
        var click = Input.Pressed(_mouse, _prevMouse);
        if (_btnSp.Clicked(_vmouse, click))
        {
            StartCampaign(GameMode.SinglePlayer);
        }
        else if (_btnHs.Clicked(_vmouse, click))
        {
            StartCampaign(GameMode.Hotseat);
        }
        else if (_btnLoad.Clicked(_vmouse, click))
        {
            TryLoadLatest();
        }
        else if (_btnCodex.Clicked(_vmouse, click))
        {
            _screen = Screen.Codex;
            _codexScroll = 0;
        }
        else if (_btnQuit.Clicked(_vmouse, click))
        {
            Exit();
        }
    }

    private void UpdateCodex()
    {
        if (Input.Pressed(_mouse, _prevMouse) && _btnBack.Clicked(_vmouse, true))
        {
            _screen = Screen.Menu;
        }

        _codexScroll = Math.Clamp(_codexScroll - Math.Sign(_mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue) * 30, 0, 3600);
    }

    private void UpdateMap(float dt)
    {
        _ = dt;
        var click = Input.Pressed(_mouse, _prevMouse);
        var release = Input.Released(_mouse, _prevMouse);
        if (_btnMenu.Clicked(_vmouse, click))
        {
            _screen = Screen.Menu;
            return;
        }

        if (_btnSave.Clicked(_vmouse, click))
        {
            var path = CampaignStore.Save(_engine.State);
            Toast("Saved to " + path);
            return;
        }

        if (_btnCodex.Clicked(_vmouse with { }, false))
        {
            // Codex from map via key C
        }

        if (_keys.IsKeyDown(Keys.C) && _prevKeys.IsKeyUp(Keys.C))
        {
            _screen = Screen.Codex;
            return;
        }

        if (_btnEnd.Clicked(_vmouse, click) && HumanTurn())
        {
            AdvancePhase();
            return;
        }

        if (!HumanTurn())
        {
            return;
        }

        if (_engine.State.Phase == TurnPhase.ResearchBuild && click)
        {
            HandleBuildClicks();
        }

        var hit = HitRegion(_vmouse);
        if (click && hit is not null)
        {
            _selectedRegion = hit;
            var units = _engine.State.Units.Where(u => u.RegionId == hit && u.Owner == _engine.State.ActiveFaction).ToList();
            _selectedUnits.Clear();
            foreach (var u in units)
            {
                _selectedUnits.Add(u.Id);
            }

            if (_engine.State.Phase == TurnPhase.DeployMove && units.Count > 0)
            {
                _dragUnit = units[0].Id;
            }
        }

        if (_dragUnit is not null)
        {
            _dragPos = _vmouse.ToVector2();
            if (release)
            {
                var dest = HitRegion(_vmouse);
                if (dest is not null && _selectedRegion is not null && dest != _selectedRegion)
                {
                    var moved = 0;
                    foreach (var id in _selectedUnits.ToList())
                    {
                        if (_engine.TryMove(id, dest))
                        {
                            moved++;
                        }
                    }

                    Toast(moved > 0 ? _engine.State.StatusMessage : _engine.State.StatusMessage);
                    if (moved > 0)
                    {
                        _selectedRegion = dest;
                    }
                }

                _dragUnit = null;
            }
        }

        if (_engine.State.Phase == TurnPhase.DeployMove)
        {
            HandleDeployKeys();
        }

        if (Input.RightPressed(_mouse, _prevMouse) && _engine.State.Phase == TurnPhase.ResearchBuild)
        {
            HandleBuildCancel();
        }

        if (_engine.State.Phase == TurnPhase.Combat && click && hit is not null &&
            _engine.State.ContestedRegionIds.Contains(hit))
        {
            if (_engine.BeginCombat(hit))
            {
                StartBattleView();
            }
        }
    }

    private void UpdateBattle(float dt)
    {
        var speed = _battleSpeed;
        _fx.Update(dt * speed);
        if (_battleAnimating)
        {
            _battleAnim -= dt * speed;
            if (_battleAnim <= 0)
            {
                _battleAnimating = false;
                if (_engine.State.ActiveBattle is { AwaitingCasualties: false, Finished: false })
                {
                    // wait for next command
                }
            }
        }

        var click = Input.Pressed(_mouse, _prevMouse);
        _btnSpeed.Label = $"Speed x{_battleSpeed}";
        if (_btnSpeed.Clicked(_vmouse, click))
        {
            _battleSpeed = _battleSpeed == 1 ? 2 : _battleSpeed == 2 ? 4 : 1;
        }

        if (_btnSkip.Clicked(_vmouse, click))
        {
            SkipBattle();
            return;
        }

        if (_engine.State.ActiveBattle is null)
        {
            _screen = Screen.Map;
            return;
        }

        var battle = _engine.State.ActiveBattle;
        if (battle.Finished)
        {
            if (click)
            {
                _engine.CloseBattle();
                _screen = Screen.Map;
                ContinueCombatQueue();
            }

            return;
        }

        if (battle.AwaitingCasualties && click)
        {
            foreach (var (id, pos) in _battlePos)
            {
                if (Vector2.Distance(pos, _vmouse.ToVector2()) < 28)
                {
                    if (_engine.AssignCasualty(id))
                    {
                        _fx.Explode(pos, Color.OrangeRed, _fxRng);
                        LayoutBattle();
                        if (_engine.State.ActiveBattle is null)
                        {
                            _screen = Screen.Map;
                        }

                        return;
                    }
                }
            }
        }

        if (_btnFight.Clicked(_vmouse, click) && !battle.AwaitingCasualties && !_battleAnimating)
        {
            FireRound();
        }

        if (_btnAutoCas.Clicked(_vmouse, click) && battle.AwaitingCasualties)
        {
            _engine.AutoAssignCasualties();
            LayoutBattle();
            if (_engine.State.ActiveBattle is null)
            {
                _screen = Screen.Map;
            }
        }

        if (_btnRetreat.Clicked(_vmouse, click))
        {
            _engine.Retreat();
            _screen = Screen.Map;
        }
    }

    private void UpdateVictory()
    {
        if (Input.Pressed(_mouse, _prevMouse))
        {
            _screen = Screen.Menu;
        }
    }

    private void DrawMenu()
    {
        _draw.TextTitle("SOL WAR 2127", new Vector2(700, 220), new Color(240, 210, 140));
        _draw.Text("A war for the solar system", new Vector2(800, 290), new Color(160, 180, 210));
        _draw.Text("Terran Concord  vs  Outer Reach Combine", new Vector2(740, 330), Color.White);
        _btnSp.Draw(_draw, _vmouse);
        _btnHs.Draw(_draw, _vmouse);
        _btnLoad.Draw(_draw, _vmouse);
        _btnCodex.Draw(_draw, _vmouse);
        _btnQuit.Draw(_draw, _vmouse);
        _draw.Text("Saves live in %LOCALAPPDATA%\\SolWar2127", new Vector2(760, 770), new Color(140, 150, 170));
        if (!string.IsNullOrEmpty(_saveNote))
        {
            _draw.Text(_saveNote, new Vector2(700, 810), Color.Orange);
        }
    }

    private void DrawCodex()
    {
        _btnBack.Draw(_draw, _vmouse);
        _draw.TextTitle("CODEX", new Vector2(220, 36), new Color(240, 210, 140));
        var y = 120 - _codexScroll;
        foreach (var (title, body) in CodexText.Sections)
        {
            _draw.Text(title, new Vector2(160, y), new Color(232, 176, 72), bold: true);
            y += 28;
            var lines = _draw.Wrap(body, new Vector2(160, y), 1600, new Color(210, 214, 224), 22);
            y += 22 * lines + 28;
        }

        y += 10;
        _draw.Text("Regions", new Vector2(160, y), new Color(232, 176, 72), bold: true);
        y += 30;
        foreach (var r in Catalog.Regions)
        {
            _draw.Text($"{r.Name}  ({r.Body})  income {r.Income}{(r.IsKeyWorld ? "  KEY" : "")}{(r.IsFactory ? "  FACTORY" : "")}",
                new Vector2(160, y), Color.White);
            y += 22;
        }
    }

    private void DrawMap()
    {
        DrawTopBar();
        DrawOrbits();
        DrawLanes();
        foreach (var def in Catalog.Regions)
        {
            DrawRegionNode(def);
        }

        if (_dragUnit is not null && _selectedRegion is not null)
        {
            var a = RegionScreen(_selectedRegion);
            _draw.Line(a, _dragPos, Color.White * 0.7f, 2f);
        }

        DrawSidePanel();
        if (_engine.State.Phase == TurnPhase.ResearchBuild)
        {
            DrawBuildPanel();
        }
        else if (_engine.State.Phase == TurnPhase.DeployMove)
        {
            DrawDeployHint();
        }
        else if (_engine.State.Phase == TurnPhase.Combat)
        {
            _draw.Text("Click a contested region to open the battle scene.", new Vector2(40, 1000), Color.White);
        }
        else if (_engine.State.Phase == TurnPhase.Income)
        {
            _draw.Text($"Income ready: {_engine.IncomeOf(_engine.State.ActiveFaction)} credits. End phase to collect and pass.",
                new Vector2(40, 1000), Color.White);
        }

        if (!HumanTurn())
        {
            _draw.Fill(0, 0, VirtualW, VirtualH, new Color(0, 0, 0, 80));
            _draw.TextCentered("AI is plotting...", new Rectangle(0, 500, VirtualW, 40), Color.White, true);
        }
    }

    private void DrawBattle(Vector2 shake)
    {
        var battle = _engine.State.ActiveBattle;
        _draw.TextTitle("BATTLE", new Vector2(40 + shake.X, 24 + shake.Y), Color.White);
        if (battle is null)
        {
            return;
        }

        var region = Catalog.RegionById[battle.RegionId];
        _draw.Text($"{region.Name}   Round {Math.Max(1, battle.Round)}", new Vector2(40, 90), new Color(200, 210, 230));
        _draw.Fill(0, 140, VirtualW, 780, new Color(6, 8, 18, 90));

        foreach (var unit in _engine.State.Units.Where(u => u.RegionId == battle.RegionId))
        {
            if (!_battlePos.TryGetValue(unit.Id, out var pos))
            {
                continue;
            }

            pos += shake;
            var facing = unit.Owner == battle.Attacker ? 0 : MathF.PI;
            ShipArt.DrawUnit(_draw, unit.Type, pos, 1.15f, ShipArt.FactionColor(unit.Owner), facing, _time, false);
            if (unit.DisabledThisRound)
            {
                _draw.Text("OFFLINE", pos + new Vector2(-28, 26), Color.MediumPurple);
            }
        }

        _fx.Draw(_draw);
        if (_fx.Flash > 0)
        {
            _draw.Fill(0, 0, VirtualW, VirtualH, Color.White * (_fx.Flash * 0.25f));
        }

        var logY = 150;
        foreach (var line in battle.Log.TakeLast(8))
        {
            _draw.Text(line.Text, new Vector2(40, logY), new Color(180, 190, 210));
            logY += 20;
        }

        if (battle.AwaitingCasualties)
        {
            var who = battle.AttackerMustAssign ? Catalog.FactionName(battle.Attacker) : Catalog.FactionName(battle.Defender);
            var hits = battle.AttackerMustAssign ? battle.PendingDefenderHits : battle.PendingAttackerHits;
            _draw.Text($"{who}: click a unit to assign a casualty ({hits} remaining).", new Vector2(40, 940), Color.Orange);
        }

        if (battle.Finished)
        {
            _draw.Fill(560, 480, 800, 80, new Color(8, 10, 18, 230));
            _draw.TextCentered(battle.Log.LastOrDefault()?.Text ?? "Battle over. Click to continue.", new Rectangle(560, 480, 800, 80), Color.White, true);
        }

        _btnFight.Enabled = !battle.AwaitingCasualties && !battle.Finished && !_battleAnimating;
        _btnAutoCas.Enabled = battle.AwaitingCasualties;
        _btnFight.Draw(_draw, _vmouse);
        _btnAutoCas.Draw(_draw, _vmouse);
        _btnRetreat.Draw(_draw, _vmouse);
        _btnSkip.Draw(_draw, _vmouse);
        _btnSpeed.Draw(_draw, _vmouse);
    }

    private void DrawVictory()
    {
        _draw.TextTitle("VICTORY", new Vector2(820, 360), new Color(240, 210, 140));
        _draw.TextCentered(_engine.State.VictoryReason, new Rectangle(360, 460, 1200, 40), Color.White, true);
        _draw.TextCentered("Click to return to the menu", new Rectangle(360, 530, 1200, 40), new Color(180, 190, 210));
    }

    private void DrawTopBar()
    {
        _draw.Fill(0, 0, VirtualW, 78, new Color(8, 10, 18, 220));
        _btnMenu.Draw(_draw, _vmouse);
        _btnSave.Draw(_draw, _vmouse);
        _btnEnd.Enabled = HumanTurn() && _engine.State.Phase != TurnPhase.GameOver;
        _btnEnd.Draw(_draw, _vmouse);
        var f = _engine.State.ActiveFaction;
        _draw.Text($"{Catalog.FactionName(f)}   Turn {_engine.State.TurnNumber}   {_engine.State.Phase}", new Vector2(280, 18), ShipArt.FactionColor(f), true);
        _draw.Text($"Credits {_engine.Active.Credits}    Income {_engine.IncomeOf(f)}    Key worlds {_engine.KeyWorldsHeld(f)}/{Catalog.KeyWorldsToWin}",
            new Vector2(280, 46), Color.White);
        _draw.Text(_engine.State.StatusMessage, new Vector2(900, 46), new Color(180, 190, 210));
    }

    private void DrawOrbits()
    {
        var sun = new Vector2(780, 540);
        _draw.Glow(sun, 46, new Color(255, 190, 70), 6);
        _draw.FillCircle(sun, 16, new Color(255, 230, 160));
        float[] rings = [70, 120, 175, 240, 310, 390, 470, 540, 610];
        foreach (var r in rings)
        {
            _draw.Circle(sun, r, new Color(50, 70, 110, 90), 64, 1f);
        }
    }

    private void DrawLanes()
    {
        foreach (var def in Catalog.Regions)
        {
            var a = RegionScreen(def.Id);
            foreach (var adj in def.Adjacent)
            {
                if (string.CompareOrdinal(def.Id, adj) > 0)
                {
                    continue;
                }

                _draw.Line(a, RegionScreen(adj), new Color(70, 90, 130, 140), 1.2f);
            }
        }
    }

    private void DrawRegionNode(RegionDef def)
    {
        var p = RegionScreen(def.Id);
        var owner = _engine.State.Regions[def.Id].Owner;
        var col = ShipArt.FactionColor(owner);
        var selected = _selectedRegion == def.Id;
        var contested = _engine.State.Regions[def.Id].Contested || _engine.State.ContestedRegionIds.Contains(def.Id);
        var radius = def.Kind == RegionKind.World ? 16f : 11f;
        if (def.Id is Catalog.ConcordCapitalId or Catalog.CombineCapitalId)
        {
            radius = 20f;
        }

        _draw.Glow(p, radius + 8, col * 0.7f, 3);
        _draw.FillCircle(p, radius, col * 0.85f);
        _draw.Circle(p, radius + 1, selected ? Color.White : Color.Black * 0.4f, 24, selected ? 2.4f : 1.2f);
        if (contested)
        {
            _draw.Circle(p, radius + 6, Color.OrangeRed, 24, 2f);
        }

        if (def.IsKeyWorld)
        {
            _draw.Circle(p, radius + 3, Color.Gold * 0.7f, 20, 1f);
        }

        var hover = Vector2.Distance(p, _vmouse.ToVector2()) < 22;
        if (selected || hover || def.IsKeyWorld || def.Id is Catalog.ConcordCapitalId or Catalog.CombineCapitalId)
        {
            _draw.Text(def.Name, p + new Vector2(radius + 4, -8), Color.White);
        }

        _draw.Text(def.Income.ToString(), p + new Vector2(-4, radius + 2), new Color(220, 220, 180));
        var count = _engine.State.Units.Count(u => u.RegionId == def.Id);
        if (count > 0)
        {
            _draw.Text(count.ToString(), p + new Vector2(-4, -radius - 16), Color.White, true);
        }
    }

    private void DrawSidePanel()
    {
        _draw.Fill(1480, 90, 420, 960, new Color(8, 10, 18, 230));
        _draw.Rect(new Rectangle(1480, 90, 420, 960), new Color(60, 70, 90));
        if (_selectedRegion is null)
        {
            _draw.Text("Select a region", new Vector2(1510, 120), Color.White);
            return;
        }

        var def = Catalog.RegionById[_selectedRegion];
        var st = _engine.State.Regions[_selectedRegion];
        _draw.Text(def.Name, new Vector2(1510, 110), Color.White, true);
        _draw.Text(def.Body, new Vector2(1510, 138), new Color(170, 180, 200));
        _draw.Text($"Owner: {Catalog.FactionName(st.Owner)}", new Vector2(1510, 168), ShipArt.FactionColor(st.Owner));
        _draw.Text($"Income {def.Income}   {def.Kind}{(def.IsFactory ? "  Factory" : "")}{(def.IsKeyWorld ? "  Key" : "")}",
            new Vector2(1510, 194), Color.White);
        _draw.Wrap(def.Codex, new Vector2(1510, 226), 370, new Color(190, 196, 210));
        var y = 300;
        _draw.Text("Garrison", new Vector2(1510, y), new Color(232, 176, 72), true);
        y += 28;
        foreach (var group in _engine.State.Units.Where(u => u.RegionId == _selectedRegion).GroupBy(u => (u.Owner, u.Type)))
        {
            var u = Catalog.Units[group.Key.Type];
            _draw.Text($"{Catalog.FactionName(group.Key.Owner)}  {u.ShortName} x{group.Count()}  mv {group.First().RemainingMove}",
                new Vector2(1510, y), ShipArt.FactionColor(group.Key.Owner));
            y += 22;
        }
    }

    private void DrawBuildPanel()
    {
        _draw.Fill(20, 848, 1440, 220, new Color(8, 10, 18, 230));
        _draw.Text("Research / Build   click a unit to queue, right-click to cancel one. Tech is on the lower row.",
            new Vector2(36, 856), Color.White);
        var x = 36;
        foreach (var u in Catalog.Units.Values)
        {
            var r = new Rectangle(x, 884, 130, 70);
            var hover = r.Contains(_vmouse);
            _draw.Fill(r, hover ? new Color(40, 36, 24) : new Color(20, 22, 32));
            _draw.Rect(r, _buildPick == u.Id ? Color.Gold : new Color(70, 70, 80));
            _draw.Text(u.ShortName, new Vector2(x + 8, 890), Color.White, true);
            _draw.Text($"{u.Cost} cr  A{u.Attack} D{u.Defense}", new Vector2(x + 8, 914), new Color(180, 190, 200));
            var queued = _engine.Active.PendingDeploy.GetValueOrDefault(u.Id);
            _draw.Text($"queued {queued}", new Vector2(x + 8, 934), Color.Gold);
            x += 138;
        }

        var tx = 36;
        foreach (var t in Catalog.Techs.Values)
        {
            var r = new Rectangle(tx, 964, 220, 56);
            var done = _engine.Active.Researched.Contains(t.Id);
            _draw.Fill(r, done ? new Color(20, 40, 28) : new Color(20, 22, 32));
            _draw.Rect(r, done ? Color.LimeGreen : new Color(80, 80, 90));
            _draw.Text(t.Name, new Vector2(tx + 8, 970), Color.White);
            _draw.Text(done ? "complete" : $"{t.Cost} cr", new Vector2(tx + 8, 992), Color.Gold);
            tx += 228;
        }
    }

    private void DrawDeployHint()
    {
        _draw.Fill(20, 980, 1440, 80, new Color(8, 10, 18, 220));
        var pending = string.Join("  ", _engine.Active.PendingDeploy.Select(kv => $"{Catalog.Units[kv.Key].ShortName} x{kv.Value}"));
        _draw.Text("Deploy queued units by selecting a factory you own, then pressing 1-0 for unit types. Drag stacks to move.",
            new Vector2(36, 992), Color.White);
        _draw.Text(string.IsNullOrEmpty(pending) ? "Nothing left to deploy." : "Pending: " + pending, new Vector2(36, 1018), Color.Gold);
    }

    private void HandleBuildClicks()
    {
        var x = 36;
        foreach (var u in Catalog.Units.Values)
        {
            var r = new Rectangle(x, 884, 130, 70);
            if (r.Contains(_vmouse))
            {
                _buildPick = u.Id;
                if (!_engine.TryQueueBuild(u.Id))
                {
                    Toast(_engine.State.StatusMessage);
                }
                else
                {
                    Toast(_engine.State.StatusMessage);
                }

                return;
            }

            x += 138;
        }

        var tx = 36;
        foreach (var t in Catalog.Techs.Values)
        {
            var r = new Rectangle(tx, 964, 220, 56);
            if (r.Contains(_vmouse))
            {
                if (!_engine.TryResearch(t.Id))
                {
                    Toast(_engine.State.StatusMessage);
                }
                else
                {
                    Toast(_engine.State.StatusMessage);
                }

                return;
            }

            tx += 228;
        }
    }

    private void HandleDeployKeys()
    {
        if (_selectedRegion is null)
        {
            return;
        }

        var map = new (Keys Key, UnitTypeId Type)[]
        {
            (Keys.D1, UnitTypeId.NeedleSwarm),
            (Keys.D2, UnitTypeId.IronLegion),
            (Keys.D3, UnitTypeId.SiegeWalker),
            (Keys.D4, UnitTypeId.CipherLance),
            (Keys.D5, UnitTypeId.RailFrigate),
            (Keys.D6, UnitTypeId.GhostCorvette),
            (Keys.D7, UnitTypeId.ArkCarrier),
            (Keys.D8, UnitTypeId.AegisDreadnought),
            (Keys.D9, UnitTypeId.HeliosLance),
            (Keys.D0, UnitTypeId.AegisLattice)
        };

        foreach (var (key, type) in map)
        {
            if (_keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key))
            {
                if (!_engine.TryDeploy(_selectedRegion, type))
                {
                    Toast(_engine.State.StatusMessage);
                }
                else
                {
                    Toast(_engine.State.StatusMessage);
                }
            }
        }
    }

    private void HandleBuildCancel()
    {
        var x = 36;
        foreach (var u in Catalog.Units.Values)
        {
            var r = new Rectangle(x, 884, 130, 70);
            if (r.Contains(_vmouse))
            {
                _engine.TryCancelBuild(u.Id);
                Toast(_engine.State.StatusMessage);
                return;
            }

            x += 138;
        }
    }

    private void AdvancePhase()
    {
        if (_engine.State.Phase == TurnPhase.DeployMove)
        {
            AutoDeployRemaining();
        }

        _engine.EndPhase();
        Toast(_engine.State.StatusMessage);

        if (_engine.State.Phase == TurnPhase.Combat && HumanTurn())
        {
            _engine.RefreshContested();
            var first = _engine.State.ContestedRegionIds.FirstOrDefault();
            if (first is not null && _engine.BeginCombat(first))
            {
                StartBattleView();
            }
        }

        if (!HumanTurn() && _engine.State.Victor is null)
        {
            new AiOpponent(_engine).PlayTurn();
            Toast(_engine.State.StatusMessage);
        }
    }

    private void AutoDeployRemaining()
    {
        var factories = Catalog.Regions
            .Where(r => r.IsFactory && _engine.State.Regions[r.Id].Owner == _engine.State.ActiveFaction)
            .OrderByDescending(r => r.Id == _selectedRegion)
            .ThenByDescending(r => r.Income);
        foreach (var (type, count) in _engine.Active.PendingDeploy.ToList())
        {
            var left = count;
            foreach (var f in factories)
            {
                while (left > 0 && _engine.TryDeploy(f.Id, type))
                {
                    left--;
                }
            }
        }
    }

    private void StartCampaign(GameMode mode)
    {
        _engine.NewCampaign(mode, Environment.TickCount);
        _selectedRegion = "earth";
        _screen = Screen.Map;
        Toast(_engine.State.StatusMessage);
    }

    private void TryLoadLatest()
    {
        var saves = CampaignStore.ListSaves();
        if (saves.Count == 0)
        {
            _saveNote = "No saves found in " + CampaignStore.DefaultDirectory();
            return;
        }

        var state = CampaignStore.Load(saves[0]);
        _engine = new GameEngine(state, new SeededRng(state.Seed == 0 ? 1 : state.Seed));
        _screen = state.Victor is null ? Screen.Map : Screen.Victory;
        _saveNote = "Loaded " + saves[0];
    }

    private void StartBattleView()
    {
        _fx.Clear();
        LayoutBattle();
        _screen = Screen.Battle;
        _battleAnimating = false;
    }

    private void LayoutBattle()
    {
        _battlePos.Clear();
        var battle = _engine.State.ActiveBattle;
        if (battle is null)
        {
            return;
        }

        void Place(FactionId owner, float x0)
        {
            var list = _engine.State.Units.Where(u => u.RegionId == battle.RegionId && u.Owner == owner).ToList();
            for (var i = 0; i < list.Count; i++)
            {
                var col = i % 4;
                var row = i / 4;
                _battlePos[list[i].Id] = new Vector2(x0 + col * 70, 280 + row * 80);
            }
        }

        Place(battle.Attacker, 280);
        Place(battle.Defender, 1400);
    }

    private void FireRound()
    {
        var battle = _engine.State.ActiveBattle;
        if (battle is null)
        {
            return;
        }

        _engine.ResolveCombatRound();
        battle = _engine.State.ActiveBattle;
        if (battle is null)
        {
            _screen = Screen.Map;
            return;
        }

        foreach (var shot in battle.LastShots)
        {
            if (!_battlePos.TryGetValue(shot.SourceId, out var from))
            {
                continue;
            }

            var enemies = _battlePos.Where(kv =>
            {
                var u = _engine.State.Units.FirstOrDefault(x => x.Id == kv.Key);
                return u is not null && u.Owner != shot.SourceOwner;
            }).Select(kv => kv.Value).ToList();
            var to = enemies.Count == 0
                ? from + new Vector2(shot.SourceOwner == battle.Attacker ? 400 : -400, 0)
                : enemies[_fxRng.Next(enemies.Count)];
            _fx.SpawnShot(from, to, shot, _fxRng);
            if (shot.Hit)
            {
                _fx.Explode(to, Color.Orange, _fxRng);
            }
        }

        _battleAnimating = true;
        _battleAnim = 0.8f;
        LayoutBattle();
    }

    private void SkipBattle()
    {
        var guard = 0;
        while (_engine.State.ActiveBattle is { Finished: false } && guard++ < 40)
        {
            if (_engine.State.ActiveBattle.AwaitingCasualties)
            {
                _engine.AutoAssignCasualties();
            }
            else
            {
                _engine.ResolveCombatRound();
            }
        }

        if (_engine.State.ActiveBattle is { Finished: true })
        {
            _engine.CloseBattle();
        }

        _screen = Screen.Map;
        ContinueCombatQueue();
    }

    private void ContinueCombatQueue()
    {
        _engine.RefreshContested();
        var next = _engine.State.ContestedRegionIds.FirstOrDefault();
        if (next is not null && HumanTurn() && _engine.BeginCombat(next))
        {
            StartBattleView();
        }
    }

    private bool HumanTurn() => _engine.State.Factions[_engine.State.ActiveFaction].IsHuman;

    private Vector2 RegionScreen(string id)
    {
        var r = Catalog.RegionById[id];
        return new Vector2(80 + r.MapX * 1360, 110 + r.MapY * 820);
    }

    private string? HitRegion(Point p)
    {
        string? best = null;
        var bestD = 22f;
        foreach (var r in Catalog.Regions)
        {
            var d = Vector2.Distance(RegionScreen(r.Id), p.ToVector2());
            if (d < bestD)
            {
                bestD = d;
                best = r.Id;
            }
        }

        return best;
    }

    private void Toast(string text)
    {
        _toast = text;
        _toastTime = 2.6f;
    }

    private Point ToVirtual(Point p)
    {
        var dest = Letterbox();
        var x = (p.X - dest.X) / (float)dest.Width * VirtualW;
        var y = (p.Y - dest.Y) / (float)dest.Height * VirtualH;
        return new Point((int)x, (int)y);
    }

    private Rectangle Letterbox()
    {
        var ww = Math.Max(1, GraphicsDevice.Viewport.Width);
        var wh = Math.Max(1, GraphicsDevice.Viewport.Height);
        var scale = Math.Min(ww / (float)VirtualW, wh / (float)VirtualH);
        var w = (int)(VirtualW * scale);
        var h = (int)(VirtualH * scale);
        return new Rectangle((ww - w) / 2, (wh - h) / 2, w, h);
    }

    private void RecreateTargets()
    {
        if (_sceneRt is { Width: VirtualW, Height: VirtualH })
        {
            return;
        }

        _sceneRt?.Dispose();
        _bloomRt?.Dispose();
        _sceneRt = new RenderTarget2D(GraphicsDevice, VirtualW, VirtualH, false, SurfaceFormat.Color, DepthFormat.None);
        _bloomRt = new RenderTarget2D(GraphicsDevice, VirtualW, VirtualH, false, SurfaceFormat.Color, DepthFormat.None);
    }

    private enum Screen
    {
        Menu,
        Codex,
        Map,
        Battle,
        Victory
    }
}
