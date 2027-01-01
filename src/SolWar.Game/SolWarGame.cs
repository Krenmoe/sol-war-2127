using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SolWar.Core;
using SolWar.Game.Net;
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
    private UnitTypeId _buildPick = UnitTypeId.Armor;
    private string _toast = "";
    private float _toastTime;
    private int _codexScroll;
    private BattleFx _fx = new();
    private readonly BattleCuts _cuts = new();
    private int _aiDifficulty = 5;
    private readonly Button[] _btnDiff = Enumerable.Range(1, 10)
        .Select(i => new Button
        {
            Label = $"{i} {Catalog.DifficultyName(i)}",
            Bounds = new Rectangle(560 + ((i - 1) % 5) * 170, 420 + ((i - 1) / 5) * 70, 160, 52)
        }).ToArray();
    private readonly Random _fxRng = new(2127);
    private float _battleAnim;
    private bool _battleAnimating;
    private int _battleSpeed = 1;
    private readonly Dictionary<Guid, Vector2> _battlePos = [];
    private readonly Dictionary<Guid, Vector2> _piecePos = [];
    private readonly string? _capturePath;
    private readonly bool _captureBattle;
    private readonly bool _captureZoom;
    private int _captureFrames;
    private readonly Button _btnWorld = new() { Label = "World", Bounds = new Rectangle(260, 20, 110, 44) };
    private string _saveNote = "";
    private OnlineSession? _online;
    private int _localSlot;
    private int _lobbyCount = 2;
    private string _joinHost = "127.0.0.1";
    private bool _editingHost;
    private bool _lobbyHostSetup;
    private readonly Button _btnHostNow = new() { Label = "Start Hosting", Bounds = new Rectangle(760, 560, 400, 48) };
    private readonly Button _btnContinue = new() { Label = "Continue", Bounds = new Rectangle(860, 980, 200, 44) };
    private readonly Button _btnSkipTut = new() { Label = "Skip Tutorial", Bounds = new Rectangle(1080, 980, 200, 44) };

    private readonly Button _btnSp = new() { Label = "Single Player vs AI", Bounds = new Rectangle(560, 360, 380, 48) };
    private readonly Button _btnTut = new() { Label = "Tutorial", Bounds = new Rectangle(980, 360, 380, 48) };
    private readonly Button _btnHs = new() { Label = "Hotseat 2 Players", Bounds = new Rectangle(560, 420, 380, 48) };
    private readonly Button _btnHs4 = new() { Label = "Hotseat 4 Commanders", Bounds = new Rectangle(980, 420, 380, 48) };
    private readonly Button _btnHost = new() { Label = "Online Host", Bounds = new Rectangle(560, 480, 380, 48) };
    private readonly Button _btnJoin = new() { Label = "Online Join", Bounds = new Rectangle(980, 480, 380, 48) };
    private readonly Button _btnLoad = new() { Label = "Load Campaign", Bounds = new Rectangle(560, 540, 380, 48) };
    private readonly Button _btnCodex = new() { Label = "Codex", Bounds = new Rectangle(980, 540, 380, 48) };
    private readonly Button _btnQuit = new() { Label = "Quit", Bounds = new Rectangle(760, 610, 400, 48) };
    private readonly Button _btnLobby2 = new() { Label = "2 Players", Bounds = new Rectangle(560, 360, 240, 44) };
    private readonly Button _btnLobby3 = new() { Label = "3 Players", Bounds = new Rectangle(820, 360, 240, 44) };
    private readonly Button _btnLobby4 = new() { Label = "4 Players", Bounds = new Rectangle(1080, 360, 240, 44) };
    private readonly Button _btnStartNet = new() { Label = "Start Match", Bounds = new Rectangle(760, 620, 400, 48) };
    private readonly Button _btnConnect = new() { Label = "Connect", Bounds = new Rectangle(760, 560, 400, 48) };
    private readonly Button _btnEnd = new() { Label = "End Phase", Bounds = new Rectangle(1680, 20, 210, 44), Accent = new Color(90, 200, 140) };
    private readonly Button _btnMenu = new() { Label = "Menu", Bounds = new Rectangle(20, 20, 110, 44) };
    private readonly Button _btnSave = new() { Label = "Save", Bounds = new Rectangle(140, 20, 110, 44) };
    private readonly Button _btnFight = new() { Label = "Resolve Round", Bounds = new Rectangle(40, 980, 200, 48) };
    private readonly Button _btnAutoCas = new() { Label = "Auto Casualties", Bounds = new Rectangle(260, 980, 200, 48) };
    private readonly Button _btnRetreat = new() { Label = "Retreat", Bounds = new Rectangle(480, 980, 160, 48), Accent = new Color(220, 90, 80) };
    private readonly Button _btnSkip = new() { Label = "Skip Battle", Bounds = new Rectangle(660, 980, 160, 48) };
    private readonly Button _btnSpeed = new() { Label = "Speed x1", Bounds = new Rectangle(840, 980, 140, 48) };
    private readonly Button _btnBack = new() { Label = "Back", Bounds = new Rectangle(40, 40, 140, 44) };

    public SolWarGame(string? capturePath = null, bool captureBattle = false, bool captureZoom = false)
    {
        _capturePath = capturePath;
        _captureBattle = captureBattle;
        _captureZoom = captureZoom;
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
        Window.Title = "World War 2027";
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
        WorldMap.Board = LoadBoard();
        if (WorldMap.Board is null)
        {
            WorldMap.Atlas = MapAtlas.Load(GraphicsDevice);
        }
        else
        {
            WorldMap.LoadBoardMeta(ResolveMapDir(), GraphicsDevice);
        }

        ShipArt.Load(GraphicsDevice);
        WorldMap.ResetCamera();
        if (_capturePath is not null)
        {
            StartCampaign(GameMode.Hotseat, 2);
            _toastTime = 0;
            if (_captureZoom)
            {
                _selectedRegion = "washington";
                WorldMap.ZoomTo(Catalog.RegionById["washington"]);
            }
            if (_captureBattle)
            {
                PrepareCaptureBattle();
                _toastTime = 0;
            }
        }
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        _toastTime = Math.Max(0, _toastTime - dt);
        TickPieceSlides(dt);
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
            else if (_screen == Screen.Map && WorldMap.Zoom > 1.05f)
            {
                WorldMap.ResetCamera();
            }
            else if (_screen is Screen.Map or Screen.Lobby or Screen.Difficulty)
            {
                _online?.Dispose();
                _online = null;
                _screen = Screen.Menu;
            }
            else
            {
                Exit();
            }
        }

        PumpOnline();

        switch (_screen)
        {
            case Screen.Menu:
                UpdateMenu();
                break;
            case Screen.Lobby:
                UpdateLobby();
                break;
            case Screen.Difficulty:
                UpdateDifficulty();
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
        GraphicsDevice.Clear(_screen == Screen.Map ? new Color(92, 68, 46) : new Color(4, 6, 16));
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
        var shake = Vector2.Zero;
        if (_screen == Screen.Battle && _fx.Shake > 0)
        {
            shake = new Vector2(MathF.Sin(_time * 40) * _fx.Shake, MathF.Cos(_time * 33) * _fx.Shake);
        }

        if (_screen != Screen.Map)
        {
            _stars.Draw(_draw, VirtualW, VirtualH, shake * 0.05f);
        }
        switch (_screen)
        {
            case Screen.Menu:
                DrawMenu();
                break;
            case Screen.Lobby:
                DrawLobby();
                break;
            case Screen.Difficulty:
                DrawDifficulty();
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
        if (_screen == Screen.Battle)
        {
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            _spriteBatch.Draw(_bloomRt, dest, Color.White * 0.55f);
            _spriteBatch.Draw(_bloomRt, new Rectangle(dest.X - 2, dest.Y, dest.Width, dest.Height), Color.White * 0.18f);
            _spriteBatch.Draw(_bloomRt, new Rectangle(dest.X + 2, dest.Y, dest.Width, dest.Height), Color.White * 0.18f);
            _spriteBatch.End();
        }

        if (_capturePath is not null && ++_captureFrames > 12 && (!_captureBattle || !_cuts.Active))
        {
            SaveCapture(_capturePath);
            Exit();
        }

        base.Draw(gameTime);
    }

    private void UpdateMenu()
    {
        var click = Input.Pressed(_mouse, _prevMouse);
        if (_btnSp.Clicked(_vmouse, click))
        {
            _screen = Screen.Difficulty;
        }
        else if (_btnTut.Clicked(_vmouse, click))
        {
            StartCampaign(GameMode.Tutorial);
        }
        else if (_btnHs.Clicked(_vmouse, click))
        {
            StartCampaign(GameMode.Hotseat, 2);
        }
        else if (_btnHs4.Clicked(_vmouse, click))
        {
            StartCampaign(GameMode.Hotseat, 4);
        }
        else if (_btnHost.Clicked(_vmouse, click))
        {
            _online?.Dispose();
            _online = null;
            _lobbyHostSetup = true;
            _editingHost = false;
            _screen = Screen.Lobby;
        }
        else if (_btnJoin.Clicked(_vmouse, click))
        {
            _screen = Screen.Lobby;
            _lobbyHostSetup = false;
            _editingHost = true;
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

        if (_engine.State.Mode == GameMode.Tutorial && click)
        {
            if (_btnSkipTut.Clicked(_vmouse, true))
            {
                _engine.State.TutorialComplete = true;
                _engine.State.TutorialStep = TutorialScript.Steps.Length - 1;
                return;
            }

            if (TutorialScript.Current(_engine.State).Id == "welcome" && _btnContinue.Clicked(_vmouse, true))
            {
                TutorialScript.Notify(_engine.State, "continue");
                return;
            }
        }

        if (_btnWorld.Clicked(_vmouse, click))
        {
            WorldMap.ResetCamera();
            return;
        }

        var wheel = _mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue;
        if (wheel != 0 && WorldMap.MapBounds.Contains(_vmouse))
        {
            WorldMap.NudgeZoom(wheel > 0 ? 0.35f : -0.35f, _vmouse.ToVector2());
        }

        if (_btnEnd.Clicked(_vmouse, click) && HumanTurn())
        {
            if (_engine.State.Mode == GameMode.Online && _online is { IsHost: false })
            {
                Issue(new NetCommand { Kind = NetCommandKind.EndPhase, Player = _engine.State.ActivePlayer });
            }
            else
            {
                AdvancePhase();
                BroadcastState();
            }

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
        if (click && hit is not null && _engine.State.Phase == TurnPhase.DeployMove &&
            _selectedRegion is not null && hit != _selectedRegion && LegalDestinations().Contains(hit))
        {
            MoveSelected(hit);
        }
        else if (click && hit is not null)
        {
            _selectedRegion = hit;
            WorldMap.ZoomTo(Catalog.RegionById[hit]);
            var units = _engine.State.Units.Where(u => u.RegionId == hit && u.Controller == _engine.State.ActivePlayer).ToList();
            if (hit == "washington")
            {
                TutorialScript.Notify(_engine.State, "select_capital");
            }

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
                    MoveSelected(dest);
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
            if (Issue(new NetCommand { Kind = NetCommandKind.BeginCombat, RegionId = hit, Player = _engine.State.ActivePlayer }))
            {
                StartBattleView();
            }
        }
    }

    private void UpdateBattle(float dt)
    {
        var speed = _battleSpeed;
        _fx.Update(dt * speed);
        _cuts.Update(dt * speed);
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
                Issue(new NetCommand { Kind = NetCommandKind.CloseBattle, Player = _engine.State.ActivePlayer });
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
                    if (Issue(new NetCommand { Kind = NetCommandKind.AssignCasualty, UnitId = id, Player = _engine.State.ActivePlayer }))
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
            Issue(new NetCommand { Kind = NetCommandKind.ResolveRound, Player = _engine.State.ActivePlayer });
            FireRoundVisuals();
            if (_engine.State.ActiveBattle is not null)
            {
                _cuts.BeginRound(_engine.State.ActiveBattle);
            }
        }

        if (_btnAutoCas.Clicked(_vmouse, click) && battle.AwaitingCasualties)
        {
            Issue(new NetCommand { Kind = NetCommandKind.AutoCasualties, Player = _engine.State.ActivePlayer });
            LayoutBattle();
            if (_engine.State.ActiveBattle is null)
            {
                _screen = Screen.Map;
            }
        }

        if (_btnRetreat.Clicked(_vmouse, click))
        {
            Issue(new NetCommand { Kind = NetCommandKind.Retreat, Player = _engine.State.ActivePlayer });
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
        _draw.TextTitle("WORLD WAR 2027", new Vector2(680, 180), new Color(240, 210, 140));
        _draw.Text("A fictional board-game war on a real world map", new Vector2(700, 250), new Color(160, 180, 210));
        _draw.Text("US-led Maritime Alliance  vs  China-led Continental Axis", new Vector2(640, 290), Color.White);
        _btnSp.Draw(_draw, _vmouse);
        _btnTut.Draw(_draw, _vmouse);
        _btnHs.Draw(_draw, _vmouse);
        _btnHs4.Draw(_draw, _vmouse);
        _btnHost.Draw(_draw, _vmouse);
        _btnJoin.Draw(_draw, _vmouse);
        _btnLoad.Draw(_draw, _vmouse);
        _btnCodex.Draw(_draw, _vmouse);
        _btnQuit.Draw(_draw, _vmouse);
        _draw.Text("Online uses TCP port 21270. Host, then others join by IP. Saves: %LOCALAPPDATA%\\SolWar2127",
            new Vector2(520, 690), new Color(140, 150, 170));
        if (!string.IsNullOrEmpty(_saveNote))
        {
            _draw.Text(_saveNote, new Vector2(700, 730), Color.Orange);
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
        if (WorldMap.Board is null)
        {
            WorldMap.Atlas?.RefreshOwners(GraphicsDevice, _engine.State);
        }

        WorldMap.Draw(_draw);
        DrawLegalHighlights();
        foreach (var def in Catalog.Regions)
        {
            DrawRegionNode(def);
        }

        DrawBoardPieces();
        _btnWorld.Draw(_draw, _vmouse);

        if (_dragUnit is not null && _selectedRegion is not null)
        {
            var a = RegionScreen(_selectedRegion);
            _draw.Line(a, _dragPos, new Color(60, 48, 32), 1.6f);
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
            _draw.Text($"Income ready: {_engine.IncomeOf(_engine.State.ActivePlayer)} credits. End phase to collect and pass.",
                new Vector2(40, 1000), Color.White);
        }

        if (!HumanTurn())
        {
            _draw.Fill(0, 0, VirtualW, VirtualH, new Color(0, 0, 0, 80));
            var wait = _engine.State.Mode == GameMode.Online ? "Waiting for the active commander..." : "AI is plotting...";
            _draw.TextCentered(wait, new Rectangle(0, 500, VirtualW, 40), Color.White, true);
        }

        DrawTutorialOverlay();
    }

    private void DrawBattle(Vector2 shake)
    {
        var battle = _engine.State.ActiveBattle;
        shake += _cuts.FocusOffset();
        _draw.TextTitle("BATTLE", new Vector2(40 + shake.X, 24 + shake.Y), Color.White);
        _draw.Fill(0, 0, VirtualW, 36, Color.Black);
        _draw.Fill(0, VirtualH - 36, VirtualW, 36, Color.Black);
        if (_cuts.Active)
        {
            _draw.TextCentered(_cuts.Caption, new Rectangle(0, 48, VirtualW, 36), Color.Gold, true);
        }
        if (battle is null)
        {
            return;
        }

        var region = Catalog.RegionById[battle.RegionId];
        _draw.Text($"{region.Name}   Round {Math.Max(1, battle.Round)}", new Vector2(40, 90), new Color(200, 210, 230));
        _draw.Text("Attacker pieces by domain: Ground, Air, Sea, Space", new Vector2(220, 200), new Color(180, 190, 210));
        _draw.Text("Defender pieces by domain: Ground, Air, Sea, Space", new Vector2(1280, 200), new Color(180, 190, 210));
        _draw.Fill(0, 140, VirtualW, 780, new Color(6, 8, 18, 90));

        foreach (var unit in CombatResolver.Participants(_engine.State, battle.RegionId))
        {
            if (!_battlePos.TryGetValue(unit.Id, out var pos))
            {
                continue;
            }

            pos += shake;
            var facing = unit.Owner == battle.Attacker ? 0 : MathF.PI;
            ShipArt.DrawUnit(_draw, unit.Type, pos, 3.4f * _cuts.Zoom(), unit.Owner, facing, _time, false);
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
        _draw.Text($"{_engine.Active.Name}   Turn {_engine.State.TurnNumber}   {_engine.State.Phase}", new Vector2(390, 18), ShipArt.FactionColor(f), true);
        _draw.Text($"Credits {_engine.Active.Credits}    Income {_engine.IncomeOf(_engine.State.ActivePlayer)}    Key worlds {_engine.KeyWorldsHeld(f)}/{Catalog.KeyWorldsToWin}",
            new Vector2(390, 46), Color.White);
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

    private void DrawLegalHighlights()
    {
        if (_engine.State.Phase != TurnPhase.DeployMove || _selectedRegion is null)
        {
            return;
        }

        foreach (var id in LegalDestinations())
        {
            var p = RegionScreen(id);
            if (!WorldMap.MapBounds.Contains(p) && Catalog.RegionById[id].Kind != RegionKind.Orbit)
            {
                continue;
            }

            _draw.Circle(p, 18f * Math.Max(1f, WorldMap.Zoom * 0.45f), new Color(92, 72, 36), 28, 2.2f);
        }
    }

    private void DrawRegionNode(RegionDef def)
    {
        var p = RegionScreen(def.Id);
        if (def.Kind != RegionKind.Orbit && !WorldMap.MapBounds.Contains(p))
        {
            return;
        }

        var selected = _selectedRegion == def.Id;
        var contested = _engine.State.Regions[def.Id].Contested || _engine.State.ContestedRegionIds.Contains(def.Id);
        if (def.Kind == RegionKind.Orbit)
        {
            var cell = WorldMap.Cell(def);
            _draw.FillPoly(cell, ShipArt.BoardWash(_engine.State.Regions[def.Id].Owner));
            _draw.Poly(cell, selected ? new Color(48, 36, 24) : new Color(78, 62, 44), selected ? 2.2f : 1.3f);
        }
        else if (selected || contested)
        {
            _draw.Circle(p, 14f * Math.Max(1f, WorldMap.Zoom * 0.4f), contested ? new Color(120, 48, 36) : new Color(236, 226, 200), 24, 2f);
        }

        if (WorldMap.Board is not null && def.Kind != RegionKind.Orbit)
        {
            return;
        }

        if (def.Kind == RegionKind.Orbit)
        {
            var orbitLabel = $"{def.Name} {def.Income}";
            var orbitSize = _draw.Measure(orbitLabel);
            _draw.Text(orbitLabel, new Vector2(p.X - orbitSize.X / 2f, p.Y - 22), new Color(42, 32, 24));
            return;
        }

        var name = def.Kind is RegionKind.Sea or RegionKind.Strait
            ? $"SZ {WorldMap.SeaNumber(def.Id)}"
            : ShortBoardName(def);
        var nameSize = _draw.Measure(name);
        var nameY = WorldMap.Zoom > 1.4f ? p.Y - 46 : p.Y - 26;
        var owner = _engine.State.Regions[def.Id].Owner;
        var nameColor = def.Kind is RegionKind.Sea or RegionKind.Strait || owner != FactionId.Neutral
            ? new Color(244, 238, 222)
            : new Color(42, 32, 24);
        var plate = owner != FactionId.Neutral || def.Kind is RegionKind.Sea or RegionKind.Strait
            ? new Color(20, 28, 36, 150)
            : new Color(236, 226, 200, 170);
        _draw.Fill((int)(p.X - nameSize.X / 2f - 3), (int)nameY, (int)nameSize.X + 6, 16, plate);
        _draw.Text(name, new Vector2(p.X - nameSize.X / 2f, nameY - 1), nameColor);

        var income = def.Income.ToString();
        var incomeSize = _draw.Measure(income, true);
        var chip = new Vector2(p.X - 8, nameY + 16);
        _draw.FillCircle(chip + new Vector2(8, 8), 9, new Color(232, 220, 190));
        _draw.Circle(chip + new Vector2(8, 8), 9, new Color(62, 50, 38), 16, 1.2f);
        _draw.Text(income, chip + new Vector2(8 - incomeSize.X / 2f, 0), new Color(42, 32, 24), true);

        if (def.Id is Catalog.MaritimeCapitalId or Catalog.AxisCapitalId)
        {
            DrawCapitalMark(p + new Vector2(16, -8));
        }

        if (def.IsFactory)
        {
            DrawFactoryMark(p + new Vector2(-22, -8));
        }
    }

    private static string ShortBoardName(RegionDef def) => def.Id switch
    {
        "washington" => "United States",
        "beijing" => "China",
        "united_kingdom" => "UK",
        "western_europe" => "W. Europe",
        "eastern_nato" => "E. NATO",
        "scandinavia" => "Scandinavia",
        "russia_west" => "W. Russia",
        "russia_east" => "E. Russia",
        "latin_america" => "Latin America",
        "southeast_asia" => "S.E. Asia",
        "central_asia" => "C. Asia",
        "middle_east" => "Middle East",
        "west_africa" => "W. Africa",
        "east_africa" => "E. Africa",
        "north_korea" => "N. Korea",
        "south_korea" => "S. Korea",
        "philippines" => "Philippines",
        _ => def.Name
    };

    private void DrawBoardPieces()
    {
        var zoomed = WorldMap.Zoom > 1.4f;
        foreach (var regionGroup in _engine.State.Units.GroupBy(u => u.RegionId))
        {
            var def = Catalog.RegionById[regionGroup.Key];
            var origin = RegionScreen(regionGroup.Key);
            if (def.Kind != RegionKind.Orbit && !WorldMap.MapBounds.Contains(origin))
            {
                continue;
            }

            var stacks = regionGroup
                .GroupBy(u => (u.Owner, u.Type))
                .OrderBy(g => g.Key.Owner)
                .ThenBy(g => g.Key.Type)
                .ToList();

            var scale = zoomed ? 2.35f : 1.12f;
            var colStep = zoomed ? 78f : 34f;
            var rowStep = zoomed ? 62f : 28f;
            var cols = Math.Min(zoomed ? 4 : 3, stacks.Count);
            var rows = (stacks.Count + cols - 1) / cols;
            for (var i = 0; i < stacks.Count; i++)
            {
                var list = stacks[i].OrderBy(u => u.Id).ToList();
                var col = i % cols;
                var row = i / cols;
                var pos = origin + new Vector2((col - (cols - 1) / 2f) * colStep, (row - (rows - 1) / 2f) * rowStep);
                if (_dragUnit is not null && list.Any(u => _selectedUnits.Contains(u.Id)))
                {
                    pos = _dragPos;
                }

                var dest = ShipArt.DrawUnit(_draw, list[0].Type, pos, scale, list[0].Owner, 0, _time, false);
                DrawStackNumber(dest, list.Count, list[0].Owner, zoomed);
            }
        }
    }

    private void DrawStackNumber(Rectangle dest, int count, FactionId owner, bool zoomed)
    {
        if (count <= 1)
        {
            return;
        }

        var label = count.ToString();
        var size = zoomed ? 22 : 16;
        if (count >= 10)
        {
            size += 4;
        }

        var badge = new Rectangle(dest.Right - size + 2, dest.Bottom - size + 1, size, size);
        var center = new Vector2(badge.X + badge.Width / 2f, badge.Y + badge.Height / 2f);
        _draw.FillCircle(center, size / 2f, new Color(236, 226, 200));
        _draw.Circle(center, size / 2f, ShipArt.FactionColor(owner), 18, 1.6f);
        _draw.TextCentered(label, badge, new Color(28, 22, 16), bold: true);
    }

    private static string ShortName(string name) => name.Length <= 12 ? name : name[..11] + ".";

    private void DrawCapitalMark(Vector2 p)
    {
        Vector2[] star =
        [
            p + new Vector2(0, -6), p + new Vector2(2, -2), p + new Vector2(6, -2),
            p + new Vector2(3, 1), p + new Vector2(4, 6), p + new Vector2(0, 3),
            p + new Vector2(-4, 6), p + new Vector2(-3, 1), p + new Vector2(-6, -2),
            p + new Vector2(-2, -2)
        ];
        _draw.FillPoly(star, new Color(92, 68, 28));
    }

    private void DrawFactoryMark(Vector2 p)
    {
        _draw.Fill((int)p.X, (int)p.Y, 10, 8, new Color(70, 62, 52));
        _draw.Fill((int)p.X + 2, (int)p.Y - 4, 3, 4, new Color(70, 62, 52));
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
        if (st.Controller != PlayerId.None)
        {
            _draw.Text($"Commander: {_engine.Player(st.Controller).Name}", new Vector2(1510, 220), Color.White);
        }
        _draw.Wrap(def.Codex, new Vector2(1510, 250), 370, new Color(190, 196, 210));
        var y = 330;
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
        _draw.Text("Research / Build   click a piece to queue, right-click to cancel one. Tech is on the lower row.",
            new Vector2(36, 856), Color.White);
        var units = Catalog.Units.Values.ToList();
        for (var i = 0; i < units.Count; i++)
        {
            var u = units[i];
            var x = 36 + (i % 8) * 176;
            var y = 878 + (i / 8) * 48;
            var r = new Rectangle(x, y, 168, 44);
            var hover = r.Contains(_vmouse);
            _draw.Fill(r, hover ? new Color(40, 36, 24) : new Color(20, 22, 32));
            _draw.Rect(r, _buildPick == u.Id ? Color.Gold : new Color(70, 70, 80));
            ShipArt.DrawUnit(_draw, u.Id, new Vector2(x + 18, y + 22), 0.85f, _engine.State.ActiveFaction, 0, _time, false);
            _draw.Text($"{u.ShortName}  {u.Cost}cr", new Vector2(x + 36, y + 4), Color.White, true);
            var queued = _engine.Active.PendingDeploy.GetValueOrDefault(u.Id);
            _draw.Text($"A{u.Attack} D{u.Defense}  q{queued}", new Vector2(x + 36, y + 22), new Color(180, 190, 200));
        }

        var tx = 36;
        foreach (var t in Catalog.AllResearch)
        {
            var r = new Rectangle(tx, 986, 124, 56);
            var done = _engine.Active.Researched.Contains(t.Id);
            _draw.Fill(r, done ? new Color(20, 40, 28) : new Color(20, 22, 32));
            _draw.Rect(r, done ? Color.LimeGreen : new Color(80, 80, 90));
            _draw.Text(t.Name.Length > 14 ? t.Name[..14] : t.Name, new Vector2(tx + 4, 992), Color.White);
            _draw.Text(done ? "done" : $"{t.Cost} cr", new Vector2(tx + 4, 1014), Color.Gold);
            tx += 128;
        }
    }

    private void DrawDeployHint()
    {
        _draw.Fill(20, 980, 1440, 80, new Color(8, 10, 18, 220));
        var pending = string.Join("  ", _engine.Active.PendingDeploy.Select(kv => $"{Catalog.Units[kv.Key].ShortName} x{kv.Value}"));
        _draw.Text("Select a factory to deploy ground and air. Select an adjacent sea or orbit zone to deploy sea and space pieces. Drag or click a highlighted space to move.",
            new Vector2(36, 992), Color.White);
        _draw.Text(string.IsNullOrEmpty(pending) ? "Nothing left to deploy." : "Pending: " + pending, new Vector2(36, 1018), Color.Gold);
    }

    private void HandleBuildClicks()
    {
        var units = Catalog.Units.Values.ToList();
        for (var i = 0; i < units.Count; i++)
        {
            var u = units[i];
            var x = 36 + (i % 8) * 176;
            var y = 878 + (i / 8) * 48;
            var r = new Rectangle(x, y, 168, 44);
            if (r.Contains(_vmouse))
            {
                _buildPick = u.Id;
                Issue(new NetCommand { Kind = NetCommandKind.QueueBuild, Unit = u.Id, Player = _engine.State.ActivePlayer });
                Toast(_engine.State.StatusMessage);

                return;
            }
        }

        var tx = 36;
        foreach (var t in Catalog.AllResearch)
        {
            var r = new Rectangle(tx, 986, 124, 56);
            if (r.Contains(_vmouse))
            {
                Issue(new NetCommand { Kind = NetCommandKind.Research, Tech = t.Id, Player = _engine.State.ActivePlayer });
                Toast(_engine.State.StatusMessage);

                return;
            }

            tx += 128;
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
            (Keys.D1, UnitTypeId.Infantry),
            (Keys.D2, UnitTypeId.Armor),
            (Keys.D3, UnitTypeId.Artillery),
            (Keys.D4, UnitTypeId.CombatRobot),
            (Keys.D5, UnitTypeId.Destroyer),
            (Keys.D6, UnitTypeId.Submarine),
            (Keys.D7, UnitTypeId.Carrier),
            (Keys.D8, UnitTypeId.Bomber),
            (Keys.D9, UnitTypeId.Fighter),
            (Keys.D0, UnitTypeId.SamBattery)
        };

        foreach (var (key, type) in map)
        {
            if (_keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key))
            {
                Issue(new NetCommand
                {
                    Kind = NetCommandKind.Deploy,
                    RegionId = _selectedRegion,
                    Unit = type,
                    Player = _engine.State.ActivePlayer
                });
                Toast(_engine.State.StatusMessage);
            }
        }
    }

    private void HandleBuildCancel()
    {
        var units = Catalog.Units.Values.ToList();
        for (var i = 0; i < units.Count; i++)
        {
            var u = units[i];
            var x = 36 + (i % 8) * 176;
            var y = 878 + (i / 8) * 48;
            var r = new Rectangle(x, y, 168, 44);
            if (r.Contains(_vmouse))
            {
                _engine.TryCancelBuild(u.Id);
                Toast(_engine.State.StatusMessage);
                return;
            }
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
            .Where(r => r.IsFactory && _engine.State.Regions[r.Id].Controller == _engine.State.ActivePlayer)
            .OrderByDescending(r => r.Id == _selectedRegion)
            .ThenByDescending(r => r.Income);
        foreach (var (type, count) in _engine.Active.PendingDeploy.ToList())
        {
            var left = count;
            foreach (var f in factories)
            {
                var dest = Catalog.CanOccupy(type, f.Kind)
                    ? f.Id
                    : f.Adjacent.FirstOrDefault(id => Catalog.CanOccupy(type, Catalog.RegionById[id].Kind));
                while (left > 0 && dest is not null && _engine.TryDeploy(dest, type))
                {
                    left--;
                }
            }
        }
    }

    private void StartCampaign(GameMode mode, int playerCount = 2, int aiDifficulty = 5)
    {
        _online?.Dispose();
        _online = null;
        _localSlot = 0;
        _engine.NewCampaign(mode, Environment.TickCount, playerCount, aiDifficulty);
        _selectedRegion = "washington";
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
        var regionName = _engine.State.ActiveBattle is null
            ? "BATTLE"
            : Catalog.RegionById[_engine.State.ActiveBattle.RegionId].Name;
        if (_capturePath is null)
        {
            _cuts.BeginBattle(regionName);
        }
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
            var list = CombatResolver.Participants(_engine.State, battle.RegionId).Where(u => u.Owner == owner)
                .OrderBy(u => Catalog.Units[u.Type].Domain).ThenBy(u => u.Type).ToList();
            UnitDomain? last = null;
            var row = 0;
            var col = 0;
            foreach (var unit in list)
            {
                var domain = Catalog.Units[unit.Type].Domain;
                if (last is not null && domain != last)
                {
                    row++;
                    col = 0;
                }

                last = domain;
                _battlePos[unit.Id] = new Vector2(x0 + col * 78, 280 + row * 86);
                col++;
                if (col >= 4)
                {
                    col = 0;
                    row++;
                }
            }
        }

        Place(battle.Attacker, 280);
        Place(battle.Defender, 1400);
    }

    private void FireRoundVisuals()
    {
        var battle = _engine.State.ActiveBattle;
        if (battle is null)
        {
            return;
        }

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

    private bool HumanTurn()
    {
        if (!_engine.Active.IsHuman)
        {
            return false;
        }

        if (_engine.State.Mode == GameMode.Online)
        {
            return (int)_engine.State.ActivePlayer == _localSlot;
        }

        return true;
    }

    private void MoveSelected(string dest)
    {
        var moved = 0;
        foreach (var id in _selectedUnits.ToList())
        {
            var unit = _engine.State.Units.FirstOrDefault(u => u.Id == id);
            var from = unit is null ? Vector2.Zero : RegionScreen(unit.RegionId);
            if (Issue(new NetCommand
                {
                    Kind = NetCommandKind.Move,
                    UnitId = id,
                    RegionId = dest,
                    Player = _engine.State.ActivePlayer
                }))
            {
                moved++;
                _piecePos[id] = from;
            }
        }

        Toast(_engine.State.StatusMessage);
        if (moved > 0)
        {
            _selectedRegion = dest;
            _selectedUnits.Clear();
            foreach (var u in _engine.State.Units.Where(u => u.RegionId == dest && u.Controller == _engine.State.ActivePlayer))
            {
                _selectedUnits.Add(u.Id);
            }
        }
    }

    private HashSet<string> LegalDestinations()
    {
        var dests = new HashSet<string>();
        if (_selectedRegion is null || _engine.State.Phase != TurnPhase.DeployMove)
        {
            return dests;
        }

        foreach (var id in _selectedUnits)
        {
            var unit = _engine.State.Units.FirstOrDefault(u => u.Id == id);
            if (unit is null || unit.RemainingMove <= 0)
            {
                continue;
            }

            foreach (var adj in Catalog.RegionById[unit.RegionId].Adjacent)
            {
                if (Catalog.CanOccupy(unit.Type, Catalog.RegionById[adj].Kind))
                {
                    dests.Add(adj);
                }
            }
        }

        return dests;
    }

    private Vector2 PieceScreen(UnitInstance unit)
    {
        var target = RegionScreen(unit.RegionId) + new Vector2(-10, -6);
        return _piecePos.TryGetValue(unit.Id, out var pos) ? pos : target;
    }

    private void TickPieceSlides(float dt)
    {
        foreach (var unit in _engine.State.Units)
        {
            var target = RegionScreen(unit.RegionId) + new Vector2(-10, -6);
            if (!_piecePos.TryGetValue(unit.Id, out var pos))
            {
                _piecePos[unit.Id] = target;
                continue;
            }

            var next = Vector2.Lerp(pos, target, Math.Clamp(dt * 8f, 0f, 1f));
            if (Vector2.Distance(next, target) < 0.6f)
            {
                next = target;
            }

            _piecePos[unit.Id] = next;
        }
    }

    private void PrepareCaptureBattle()
    {
        _engine.State.Units.RemoveAll(u => u.RegionId is "india" or "leo_asia");
        _engine.State.Regions["india"].Owner = FactionId.Axis;
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Infantry, Owner = FactionId.Maritime, Controller = PlayerId.P0, RegionId = "india" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Armor, Owner = FactionId.Maritime, Controller = PlayerId.P0, RegionId = "india" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Fighter, Owner = FactionId.Maritime, Controller = PlayerId.P0, RegionId = "india" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.OrbitalPlatform, Owner = FactionId.Maritime, Controller = PlayerId.P0, RegionId = "leo_asia" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Armor, Owner = FactionId.Axis, Controller = PlayerId.P1, RegionId = "india" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Infantry, Owner = FactionId.Axis, Controller = PlayerId.P1, RegionId = "india" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Fighter, Owner = FactionId.Axis, Controller = PlayerId.P1, RegionId = "india" });
        _engine.State.Units.Add(new UnitInstance { Type = UnitTypeId.Satellite, Owner = FactionId.Axis, Controller = PlayerId.P1, RegionId = "leo_asia" });
        _engine.EndPhase();
        _engine.EndPhase();
        if (_engine.BeginCombat("india"))
        {
            StartBattleView();
        }
    }

    private Texture2D? LoadBoard()
    {
        var dir = ResolveMapDir();
        var path = Path.Combine(dir, "board.png");
        return File.Exists(path) ? LoadPng(path) : null;
    }

    private static string ResolveMapDir()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Content", "Map"),
            Path.Combine(Directory.GetCurrentDirectory(), "Content", "Map"),
            Path.Combine(Directory.GetCurrentDirectory(), "src", "SolWar.Game", "Content", "Map")
        ];
        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[0];
    }

    private Texture2D LoadPng(string path)
    {
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(GraphicsDevice, stream);
    }

    private void SaveCapture(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var stream = File.Create(path);
        _sceneRt!.SaveAsPng(stream, VirtualW, VirtualH);
    }

    private Vector2 RegionScreen(string id) => WorldMap.Project(Catalog.RegionById[id]);

    private string? HitRegion(Point p)
    {
        var screen = p.ToVector2();
        string? bestOrbit = null;
        var bestOrbitD = 36f;
        foreach (var r in Catalog.Regions.Where(r => r.Kind == RegionKind.Orbit))
        {
            var d = Vector2.Distance(RegionScreen(r.Id), screen);
            if (d < bestOrbitD)
            {
                bestOrbitD = d;
                bestOrbit = r.Id;
            }
        }

        if (bestOrbit is not null)
        {
            return bestOrbit;
        }

        if (!WorldMap.MapBounds.Contains(p))
        {
            return null;
        }

        if (WorldMap.Board is not null)
        {
            return WorldMap.HitBoard(screen);
        }

        return WorldMap.Atlas?.RegionAtWorld(WorldMap.ToWorld(screen));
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

    private void UpdateLobby()
    {
        var click = Input.Pressed(_mouse, _prevMouse);
        if (_btnBack.Clicked(_vmouse, click))
        {
            _online?.Dispose();
            _online = null;
            _screen = Screen.Menu;
            return;
        }

        if (_online is null)
        {
            if (_btnLobby2.Clicked(_vmouse, click)) _lobbyCount = 2;
            if (_btnLobby3.Clicked(_vmouse, click)) _lobbyCount = 3;
            if (_btnLobby4.Clicked(_vmouse, click)) _lobbyCount = 4;
            if (_lobbyHostSetup)
            {
                if (_btnHostNow.Clicked(_vmouse, click))
                {
                    _online = new OnlineSession();
                    _online.Host(_lobbyCount, "Host");
                    _localSlot = 0;
                }

                return;
            }

            HandleHostTyping();
            if (_btnConnect.Clicked(_vmouse, click))
            {
                try
                {
                    _online = new OnlineSession();
                    _online.Join(_joinHost, "Guest");
                }
                catch (Exception ex)
                {
                    _saveNote = ex.Message;
                    _online = null;
                }
            }

            return;
        }

        if (_online.IsHost)
        {
            if (_btnLobby2.Clicked(_vmouse, click)) { _lobbyCount = 2; }
            if (_btnStartNet.Clicked(_vmouse, click) && _online.LobbyNames.Count >= _online.PlayerCount)
            {
                var seed = Environment.TickCount;
                _engine.NewCampaign(GameMode.Online, seed, _online.PlayerCount);
                _online.Broadcast(new NetEnvelope
                {
                    Type = "start",
                    Seed = seed,
                    PlayerCount = _online.PlayerCount,
                    Payload = NetCommandBus.SerializeState(_engine.State)
                });
                _screen = Screen.Map;
                _selectedRegion = "washington";
            }
        }
    }

    private void DrawLobby()
    {
        _btnBack.Draw(_draw, _vmouse);
        _draw.TextTitle("ONLINE LOBBY", new Vector2(700, 180), new Color(240, 210, 140));
        if (_online is null)
        {
            _btnLobby2.Draw(_draw, _vmouse);
            _btnLobby3.Draw(_draw, _vmouse);
            _btnLobby4.Draw(_draw, _vmouse);
            _draw.Text($"Selected: {_lobbyCount} commanders. Earth and Titan stay the two main worlds.", new Vector2(620, 420), Color.White);
            if (_lobbyHostSetup)
            {
                _btnHostNow.Draw(_draw, _vmouse);
            }
            else
            {
                _draw.Text("Join a host. Type the IP, then Connect.", new Vector2(700, 450), Color.White);
                _draw.Fill(760, 480, 400, 48, new Color(20, 22, 32));
                _draw.Rect(new Rectangle(760, 480, 400, 48), Color.Gold);
                _draw.TextCentered(_joinHost + (_editingHost ? "_" : ""), new Rectangle(760, 480, 400, 48), Color.White);
                _btnConnect.Draw(_draw, _vmouse);
            }
        }
        else
        {
            _draw.Text(_online.Status, new Vector2(700, 280), Color.White);
            var y = 340;
            foreach (var name in _online.LobbyNames)
            {
                _draw.Text(name, new Vector2(760, y), Color.Gold);
                y += 28;
            }

            if (_online.IsHost)
            {
                _btnStartNet.Enabled = _online.LobbyNames.Count >= _online.PlayerCount;
                _btnStartNet.Draw(_draw, _vmouse);
            }
        }

        if (!string.IsNullOrEmpty(_saveNote))
        {
            _draw.Text(_saveNote, new Vector2(700, 700), Color.Orange);
        }
    }

    private void HandleHostTyping()
    {
        foreach (var key in _keys.GetPressedKeys())
        {
            if (_prevKeys.IsKeyDown(key))
            {
                continue;
            }

            if (key == Keys.Back && _joinHost.Length > 0)
            {
                _joinHost = _joinHost[..^1];
            }
            else if (key == Keys.OemPeriod || key == Keys.Decimal)
            {
                _joinHost += ".";
            }
            else if (key >= Keys.D0 && key <= Keys.D9)
            {
                _joinHost += (char)('0' + (key - Keys.D0));
            }
            else if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
            {
                _joinHost += (char)('0' + (key - Keys.NumPad0));
            }
        }
    }

    private void PumpOnline()
    {
        if (_online is null)
        {
            return;
        }

        while (_online.TryDequeue(out var env))
        {
            if (env.Type == "welcome")
            {
                _localSlot = env.Slot;
            }
            else if (env.Type == "lobby" && !string.IsNullOrEmpty(env.Payload))
            {
                _online.LobbyNames.Clear();
                _online.LobbyNames.AddRange(env.Payload.Split('|'));
            }
            else if (env.Type == "start")
            {
                _engine = new GameEngine(NetCommandBus.DeserializeState(env.Payload), new SeededRng(env.Seed == 0 ? 1 : env.Seed));
                _screen = Screen.Map;
                _selectedRegion = "washington";
            }
            else if (env.Type == "cmd" && env.Command is not null && _online.IsHost)
            {
                NetCommandBus.Apply(_engine, env.Command);
                BroadcastState();
                if (_engine.State.ActiveBattle is not null)
                {
                    StartBattleView();
                }
            }
            else if (env.Type == "state")
            {
                _engine = new GameEngine(NetCommandBus.DeserializeState(env.Payload), _engine.Rng);
                if (_engine.State.ActiveBattle is not null && _screen != Screen.Battle)
                {
                    StartBattleView();
                }
            }
        }
    }

    private bool Issue(NetCommand command)
    {
        command.Player = _engine.State.ActivePlayer;
        if (_online is { IsConnected: true, IsHost: false })
        {
            _online.SendToHost(new NetEnvelope { Type = "cmd", Command = command });
            return true;
        }

        var ok = NetCommandBus.Apply(_engine, command);
        BroadcastState();
        return ok;
    }

    private void BroadcastState()
    {
        if (_online is { IsHost: true })
        {
            _online.Broadcast(new NetEnvelope { Type = "state", Payload = NetCommandBus.SerializeState(_engine.State) });
        }
    }

    private void DrawTutorialOverlay()
    {
        if (_engine.State.Mode != GameMode.Tutorial)
        {
            return;
        }

        var step = TutorialScript.Current(_engine.State);
        _draw.Fill(300, 86, 1320, 70, new Color(12, 14, 22, 230));
        _draw.Rect(new Rectangle(300, 86, 1320, 70), Color.Gold);
        _draw.Text(step.Title, new Vector2(320, 94), Color.Gold, true);
        _draw.Text(step.Prompt, new Vector2(320, 120), Color.White);
        if (step.Id == "welcome")
        {
            _btnContinue.Draw(_draw, _vmouse);
        }

        _btnSkipTut.Draw(_draw, _vmouse);
    }

    private enum Screen
    {
        Menu,
        Codex,
        Map,
        Battle,
        Victory,
        Lobby,
        Difficulty
    }

    private void UpdateDifficulty()
    {
        var click = Input.Pressed(_mouse, _prevMouse);
        if (_btnBack.Clicked(_vmouse, click))
        {
            _screen = Screen.Menu;
            return;
        }

        for (var i = 0; i < _btnDiff.Length; i++)
        {
            if (_btnDiff[i].Clicked(_vmouse, click))
            {
                _aiDifficulty = i + 1;
                StartCampaign(GameMode.SinglePlayer, 2, _aiDifficulty);
                return;
            }
        }
    }

    private void DrawDifficulty()
    {
        _btnBack.Draw(_draw, _vmouse);
        _draw.TextTitle("AI DIFFICULTY", new Vector2(700, 220), new Color(240, 210, 140));
        _draw.Text("1 Recruit is easiest. 10 Impossible is hardest.", new Vector2(680, 320), Color.White);
        foreach (var btn in _btnDiff)
        {
            btn.Draw(_draw, _vmouse);
        }
    }
}
