using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.IO;

[System.Serializable]
public class SaveData
{
    public int year, week;
    public string myTeamName;
    public long budget;
    public List<Player> allPlayers;
    public List<Team> allTeams;
    public int facilityGymLevel;
    public int facilityCafeteriaLevel;
    public int facilityStreamingLevel;
    public int facilityTacticLevel;
    public int currentTacticStyle;
}

[System.Serializable]
public class Player
{
    public string id, name;
    public PositionType position;
    public string teamID;
    public int mechanics, macro, teamfight, mental, potential;
    public int condition = 100;
    public int wins, loses;
    public int age;
    public int Overall => (mechanics + macro + teamfight) / 3;
    public long Price => (long)(Overall * 1000 + potential * 500);

    public Player() { }
    public Player(string _name, PositionType _pos, bool isYoung = false)
    {
        id = System.Guid.NewGuid().ToString();
        name = _name;
        position = _pos;
        teamID = "FA";
        age = isYoung ? Random.Range(17, 20) : Random.Range(20, 28);
        int statBase = isYoung ? 40 : 60;
        mechanics = Random.Range(statBase, statBase + 30);
        macro = Random.Range(statBase, statBase + 30);
        teamfight = Random.Range(statBase, statBase + 30);
        mental = Random.Range(50, 100);
        potential = isYoung ? Random.Range(80, 100) : Random.Range(60, 90);
    }
}

[System.Serializable]
public class Team
{
    public string Name;
    public List<Player> Roster = new List<Player>();
    public int Wins, Loses;
    public int GetTeamPower()
    {
        if (Roster.Count == 0) return 0;
        return Roster.Sum(p => p.Overall);
    }
}

public enum PositionType { Top, Jungle, Mid, ADC, Support }
public enum MenuState { Dashboard, Roster, Market, Tactics, Facility, Scout, Academy }
public enum TacticStyle { Balanced, Aggressive, Defensive }

public class GameManager : MonoBehaviour
{
    [Header("핵심 데이터")]
    public Team myTeam;
    public List<Player> allPlayers = new List<Player>();
    public List<Team> allTeams = new List<Team>();
    public List<Player> academyPlayers = new List<Player>();

    public int currentYear = 2025, currentWeek = 1;
    public long myBudget = 1000000;

    public int gymLevel = 1;
    public int cafeteriaLevel = 1;
    public int streamingLevel = 1;
    public int tacticLevel = 1;
    public TacticStyle currentStyle = TacticStyle.Balanced;

    [Header("UI 연결 (패널)")]
    public GameObject startPanel;
    public GameObject mainGamePanel;
    public GameObject sideMenuPanel;

    public GameObject dashboardPanel; // 0
    public GameObject rosterPanel;    // 1
    public GameObject marketPanel;    // 2
    public GameObject tacticPanel;    // 3
    public GameObject facilityPanel;  // 4
    public GameObject scoutPanel;     // 5
    public GameObject academyPanel;   // 6
    public GameObject popupPanel;

    [Header("UI - 버튼 제어")]
    public GameObject nextWeekButtonObj; // 다음주 버튼
    public GameObject menuOpenButtonObj; // ★ [추가됨] 메뉴 열기 버튼 (게임 시작 전엔 숨김)

    [Header("UI 연결 (텍스트/버튼)")]
    public TextMeshProUGUI dateText, budgetText, newsFeedText;
    public TMP_Dropdown teamSelectDropdown;

    [Header("UI - 콘텐츠 영역")]
    public Transform rosterContent, marketContent, academyContent;
    public GameObject listSlotPrefab;

    [Header("UI - 팝업/분석/전술")]
    public TextMeshProUGUI popupNameText, popupStatText;
    public Button popupRecruitBtn, popupReleaseBtn, popupCallUpBtn;
    public TextMeshProUGUI scoutResultText;
    public TMP_Dropdown styleDropdown;
    public TextMeshProUGUI tacticInfoText;

    [Header("UI - 시설 관리 텍스트")]
    public TextMeshProUGUI gymText;
    public TextMeshProUGUI cafeteriaText;
    public TextMeshProUGUI streamingText;
    public TextMeshProUGUI tacticText;

    private Player selectedPlayer;
    private string savePath;

    void Start()
    {
        savePath = Application.persistentDataPath + "/lol_manager_save_v5.json";
        InitializeGame();
        if (!File.Exists(savePath))
        {
            GenerateDummyData();
        }
        else
        {
            LoadGame();
            if (allTeams.Count == 0) GenerateDummyData();
        }
        SetupStartScreen();
    }

    void InitializeGame()
    {
        startPanel.SetActive(true);
        mainGamePanel.SetActive(false);
        popupPanel.SetActive(false);
        sideMenuPanel.SetActive(false);

        // ★ [수정] 시작할 때 버튼들 숨기기
        if (nextWeekButtonObj != null) nextWeekButtonObj.SetActive(false);
        if (menuOpenButtonObj != null) menuOpenButtonObj.SetActive(false); // 메뉴 버튼도 숨김!

        CloseAllSubPanels();

        if (styleDropdown)
        {
            styleDropdown.ClearOptions();
            styleDropdown.AddOptions(new List<string> { "밸런스형", "공격적 운영", "수비적 운영" });
            styleDropdown.onValueChanged.AddListener(OnStyleChanged);
        }
    }

    void SetupStartScreen()
    {
        if (teamSelectDropdown != null)
        {
            teamSelectDropdown.ClearOptions();
            List<string> options = new List<string>();
            foreach (var t in allTeams) options.Add(t.Name);
            teamSelectDropdown.AddOptions(options);
        }
    }

    void GenerateDummyData()
    {
        string[] teamNames = { "T1", "GenG", "HLE", "DK", "KT", "FOX", "KDF", "NS", "DRX", "BRO" };
        allTeams.Clear(); allPlayers.Clear(); academyPlayers.Clear();
        foreach (var tName in teamNames)
        {
            Team newTeam = new Team { Name = tName };
            for (int i = 0; i < 5; i++)
            {
                Player p = new Player($"{tName}_P{i}", (PositionType)i);
                p.teamID = tName;
                newTeam.Roster.Add(p);
                allPlayers.Add(p);
            }
            allTeams.Add(newTeam);
        }
        for (int i = 0; i < 10; i++) allPlayers.Add(new Player($"FA_{i}", (PositionType)Random.Range(0, 5)));
        for (int i = 0; i < 5; i++) academyPlayers.Add(new Player($"Junior_{i}", (PositionType)i, true));
    }

    public void OnGameStartClicked()
    {
        if (teamSelectDropdown.options.Count == 0) return;

        string selectedName = teamSelectDropdown.options[teamSelectDropdown.value].text;
        myTeam = allTeams.Find(t => t.Name == selectedName);
        startPanel.SetActive(false);
        mainGamePanel.SetActive(true);

        // ★ [수정] 게임 시작하면 버튼들 보여주기!
        if (nextWeekButtonObj != null) nextWeekButtonObj.SetActive(true);
        if (menuOpenButtonObj != null) menuOpenButtonObj.SetActive(true); // 메뉴 버튼 짠!

        UpdateGlobalUI();
        ChangeMenuState(MenuState.Dashboard);
    }

    public void OnNextWeekClicked()
    {
        currentWeek++;
        if (currentWeek > 4) { currentWeek = 1; currentYear++; }
        foreach (var p in myTeam.Roster)
        {
            p.condition = Mathf.Min(100, p.condition + (gymLevel * 2));
            p.mental = Mathf.Min(100, p.mental + cafeteriaLevel);
        }
        long income = streamingLevel * 5000;
        myBudget += income;
        SimulateMatch();
        UpdateGlobalUI();
        if (newsFeedText) newsFeedText.text += $"\n(수익: +{income:N0}원)";
        SaveGame();
    }

    void SimulateMatch()
    {
        Team enemy = allTeams[Random.Range(0, allTeams.Count)];
        while (enemy == myTeam) enemy = allTeams[Random.Range(0, allTeams.Count)];
        int bonus = 0;
        if (currentStyle == TacticStyle.Aggressive) bonus = Random.Range(-20, 50);
        else if (currentStyle == TacticStyle.Defensive) bonus = 10;
        int myPower = myTeam.GetTeamPower() + (tacticLevel * 20) + bonus;
        int enemyPower = enemy.GetTeamPower();
        bool isWin = myPower >= enemyPower;
        if (isWin) { myTeam.Wins++; myBudget += 20000; } else { myTeam.Loses++; }
        if (newsFeedText) newsFeedText.text = isWin ?
            $"<color=green>승리!</color> {enemy.Name} 격파! (전력:{myPower})" :
            $"<color=red>패배..</color> {enemy.Name}에게 짐.. (전력:{myPower})";
        if (scoutResultText) scoutResultText.text = "분석 비용: 50,000원";
    }

    public void OnMenuButtonClicked(int menuIndex)
    {
        ChangeMenuState((MenuState)menuIndex);
        sideMenuPanel.SetActive(false);
    }
    public void ToggleSideMenu() => sideMenuPanel.SetActive(!sideMenuPanel.activeSelf);
    public void BackToMain() { ChangeMenuState(MenuState.Dashboard); }

    void ChangeMenuState(MenuState state)
    {
        CloseAllSubPanels();
        switch (state)
        {
            case MenuState.Dashboard: if (dashboardPanel) dashboardPanel.SetActive(true); break;
            case MenuState.Roster: if (rosterPanel) rosterPanel.SetActive(true); RefreshList(myTeam.Roster, rosterContent); break;
            case MenuState.Market: if (marketPanel) marketPanel.SetActive(true); RefreshList(allPlayers.Where(p => p.teamID == "FA").ToList(), marketContent); break;
            case MenuState.Tactics: if (tacticPanel) tacticPanel.SetActive(true); UpdateTacticUI(); break;
            case MenuState.Facility: if (facilityPanel) facilityPanel.SetActive(true); UpdateFacilityUI(); break;
            case MenuState.Scout: if (scoutPanel) scoutPanel.SetActive(true); if (scoutResultText) scoutResultText.text = "분석 비용: 50,000원"; break;
            case MenuState.Academy: if (academyPanel) academyPanel.SetActive(true); RefreshList(academyPlayers, academyContent); break;
        }
    }

    void CloseAllSubPanels()
    {
        if (dashboardPanel) dashboardPanel.SetActive(false);
        if (rosterPanel) rosterPanel.SetActive(false);
        if (marketPanel) marketPanel.SetActive(false);
        if (tacticPanel) tacticPanel.SetActive(false);
        if (facilityPanel) facilityPanel.SetActive(false);
        if (scoutPanel) scoutPanel.SetActive(false);
        if (academyPanel) academyPanel.SetActive(false);
    }

    void OnStyleChanged(int index) { currentStyle = (TacticStyle)index; UpdateTacticUI(); }
    void UpdateTacticUI()
    {
        if (tacticInfoText)
        {
            string desc = "";
            if (currentStyle == TacticStyle.Balanced) desc = "기본적인 운영입니다. (보너스 없음)";
            else if (currentStyle == TacticStyle.Aggressive) desc = "공격적! 승리 시 대박, 실수하면 쪽박.";
            else desc = "수비적! 안정적으로 버팁니다. (전력 소폭 상승)";
            tacticInfoText.text = $"[현재 전술 스타일]\n{desc}\n\n(시설 보너스: +{tacticLevel * 20})";
        }
        if (styleDropdown) styleDropdown.value = (int)currentStyle;
    }

    void UpdateGlobalUI()
    {
        dateText.text = $"{currentYear}년 {currentWeek}주차";
        budgetText.text = $"{myBudget:N0}원";
    }
    void RefreshList(List<Player> players, Transform contentArea)
    {
        foreach (Transform child in contentArea) Destroy(child.gameObject);
        foreach (var p in players)
        {
            GameObject slot = Instantiate(listSlotPrefab, contentArea);
            slot.GetComponentInChildren<TextMeshProUGUI>().text =
                $"[{p.position}] {p.name} (능력:{p.Overall} / 잠재:{p.potential})";
            slot.GetComponent<Button>().onClick.AddListener(() => OpenPlayerPopup(p));
        }
    }
    public void OpenPlayerPopup(Player p)
    {
        selectedPlayer = p;
        popupPanel.SetActive(true);
        popupNameText.text = $"{p.name} ({p.age}세)";
        popupStatText.text = $"라인전:{p.mechanics} 운영:{p.macro} 한타:{p.teamfight}\n잠재력:{p.potential}";
        bool isMine = myTeam.Roster.Contains(p);
        bool isAcademy = academyPlayers.Contains(p);
        popupRecruitBtn.gameObject.SetActive(!isMine && !isAcademy);
        popupReleaseBtn.gameObject.SetActive(isMine);
        popupCallUpBtn.gameObject.SetActive(isAcademy);
    }
    public void OnCallUpClicked()
    {
        if (myTeam.Roster.Count >= 10) return;
        academyPlayers.Remove(selectedPlayer);
        selectedPlayer.teamID = myTeam.Name;
        myTeam.Roster.Add(selectedPlayer);
        popupPanel.SetActive(false);
        RefreshList(academyPlayers, academyContent);
    }
    public void OnRecruitClicked()
    {
        if (myBudget >= selectedPlayer.Price)
        {
            myBudget -= selectedPlayer.Price;
            selectedPlayer.teamID = myTeam.Name;
            myTeam.Roster.Add(selectedPlayer);
            UpdateGlobalUI(); popupPanel.SetActive(false); RefreshList(allPlayers.Where(p => p.teamID == "FA").ToList(), marketContent);
        }
    }
    public void OnReleaseClicked()
    {
        selectedPlayer.teamID = "FA"; myTeam.Roster.Remove(selectedPlayer);
        UpdateGlobalUI(); popupPanel.SetActive(false); RefreshList(myTeam.Roster, rosterContent);
    }
    public void ClosePopup() => popupPanel.SetActive(false);
    public void UpgradeFacility(int type)
    {
        long cost = 100000;
        if (myBudget < cost) return;
        myBudget -= cost;
        if (type == 0) gymLevel++;
        else if (type == 1) cafeteriaLevel++;
        else if (type == 2) streamingLevel++;
        else if (type == 3) tacticLevel++;
        UpdateGlobalUI(); UpdateFacilityUI();
    }
    void UpdateFacilityUI()
    {
        if (gymText) gymText.text = $"체력단련실 Lv.{gymLevel}";
        if (cafeteriaText) cafeteriaText.text = $"구내식당 Lv.{cafeteriaLevel}";
        if (streamingText) streamingText.text = $"스트리밍 Lv.{streamingLevel}";
        if (tacticText) tacticText.text = $"전술회의실 Lv.{tacticLevel}";
    }
    public void AnalyzeOpponent()
    {
        long cost = 50000;
        if (myBudget < cost) return;
        myBudget -= cost;
        UpdateGlobalUI();
        int enemyPower = Random.Range(200, 400);
        scoutResultText.text = $"[분석 완료]\n전투력: {enemyPower}";
    }
    void SaveGame()
    {
        SaveData d = new SaveData();
        d.year = currentYear; d.week = currentWeek; d.myTeamName = myTeam != null ? myTeam.Name : "";
        d.budget = myBudget; d.allPlayers = allPlayers; d.allTeams = allTeams;
        d.facilityGymLevel = gymLevel; d.facilityCafeteriaLevel = cafeteriaLevel;
        d.facilityStreamingLevel = streamingLevel; d.facilityTacticLevel = tacticLevel;
        d.currentTacticStyle = (int)currentStyle;
        File.WriteAllText(savePath, JsonUtility.ToJson(d, true));
    }
    void LoadGame()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            SaveData d = JsonUtility.FromJson<SaveData>(json);
            allTeams = d.allTeams;
            allPlayers = d.allPlayers;
        }
    }
}