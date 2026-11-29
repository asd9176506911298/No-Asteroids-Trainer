using System;
using System.Collections.Generic;
using System.Globalization;

namespace NaTrainer
{
    /// <summary>
    /// UI text. Item names (tools, ores) always come from the game's own localisation for all 29 languages (GameNames.cs).
    /// The trainer's own labels are translated for the languages below; every other language falls back to English.
    /// To add a language: add a code to <c>Tab</c> with the strings in the order of <c>Keys</c>.
    /// </summary>
    public static class Strings
    {
        public static string Lang = "en";
        public static string[] Codes { get { return GameNames.Codes; } }
        public static string[] Names { get { return GameNames.LangNames; } }

        static readonly string[] Keys = {
            "waiting", "connecting", "on", "err", "live", "oxygen", "throw", "speed", "hk", "hkPress", "hkTaken",
            "money", "set", "add", "time", "day", "clock", "setDay", "setTime", "upg", "skills", "toolups", "gear", "gun",
            "tools", "allTools", "toolStats", "power", "rate", "radius", "reach", "apply", "resetOne", "resetAll",
            "devtools", "open", "reload", "done", "nochange", "failed", "note", "dayFmt", "free", "loadsave", "jet", "cargo" };

        static readonly Dictionary<string, string[]> Tab = new Dictionary<string, string[]> {
            {"en", new[]{ "Waiting for the game…", "Connecting…", "Connected", "Can't attach: ", "Live toggles", "Infinite oxygen", "Infinite throwables", "Game speed", "Set hotkey", "Press a key…", "Key in use",
              "Money & ore", "Set", "Add", "Day & time", "Day", "Time", "Set day", "Set time", "One-click upgrades", "Max all skills", "Max tool upgrades", "Max charges & gear", "Max turret upgrades",
              "Get tools", "Get all tools", "Tool stats (live)", "Power", "Rate", "Radius", "Reach", "Apply", "Restore this tool", "Restore all tools",
              "DevTools", "Open", "Reload", "Done", "Nothing to change (already max / not available)", "Failed: ",
              "Memory only: nothing is written to the game files. Please play fair: don't spoil other players' games or the leaderboards. Speed is experimental.", "Day {0}", "Free & open source. If you paid for this, ask for a refund:", "Connected to the game, waiting for it to finish loading. If you're at the menu, load a save.", "Infinite jetpack", "Infinite cargo space" }},
            {"zh-TW", new[]{ "等待遊戲中…", "連線中…", "已連線", "無法連線：", "即時開關", "無限氧氣", "無限投擲物", "全局加速", "設定快捷鍵", "請按下按鍵…", "按鍵被佔用",
              "金錢與礦物", "設定", "添加", "日期與時間", "天數", "時間", "設定天數", "設定時間", "一鍵升級", "技能全滿", "工具強化全滿", "炸藥與裝備全滿", "炮塔強化全滿",
              "獲得工具", "獲得所有工具", "工具參數（即時）", "威力", "頻率", "範圍", "距離", "套用", "恢復此工具", "恢復全部工具",
              "開發者工具", "開啟", "重新讀取", "完成", "沒有可改的項目（已是最大或不存在）", "失敗：",
              "只改記憶體，不寫入任何遊戲檔案。請公平遊玩：不要破壞他人的遊戲體驗或排行榜。加速為實驗功能。", "第 {0} 天", "免費且開源。如果你是付費取得，請要求退款：", "已連上遊戲，等待載入完成。如果在主選單，請先載入存檔。", "無限噴氣背包", "無限背包容量" }},
            {"zh-CN", new[]{ "等待游戏中…", "连接中…", "已连接", "无法连接：", "实时开关", "无限氧气", "无限投掷物", "全局加速", "设置快捷键", "请按下按键…", "按键被占用",
              "金钱与矿物", "设置", "添加", "日期与时间", "天数", "时间", "设置天数", "设置时间", "一键升级", "技能全满", "工具强化全满", "炸药与装备全满", "炮塔强化全满",
              "获得工具", "获得所有工具", "工具参数（实时）", "威力", "频率", "范围", "距离", "应用", "恢复此工具", "恢复全部工具",
              "开发者工具", "打开", "重新读取", "完成", "没有可改的项目（已是最大或不存在）", "失败：",
              "只改内存，不写入任何游戏文件。请公平游玩：不要破坏他人的游戏体验或排行榜。加速为实验功能。", "第 {0} 天", "免费且开源。如果你是付费获得的，请要求退款：", "已连接游戏，等待加载完成。如果在主菜单，请先载入存档。", "无限喷气背包", "无限背包容量" }},
            {"ja", new[]{ "ゲーム待機中…", "接続中…", "接続済み", "接続できません: ", "リアルタイム", "無限酸素", "無限投擲物", "ゲーム速度", "ホットキー", "キーを押す…", "使用中",
              "所持金と鉱石", "設定", "追加", "日付と時刻", "日数", "時刻", "日数を設定", "時刻を設定", "ワンクリック強化", "スキル最大", "ツール強化最大", "爆薬と装備最大", "砲台強化最大",
              "ツール入手", "全ツールを入手", "ツール性能（リアルタイム）", "威力", "速度", "範囲", "射程", "適用", "このツールを戻す", "全ツールを戻す",
              "DevTools", "開く", "再読込", "完了", "変更なし（最大済みか対象なし）", "失敗: ",
              "メモリのみ変更し、ゲームファイルは書き換えません。フェアにプレイし、他のプレイヤーやランキングに迷惑をかけないでください。加速は実験的機能です。", "{0} 日目", "無料・オープンソースです。有料で入手した場合は返金を求めてください：", "ゲームに接続済み。読み込み完了を待っています。メニュー画面ならセーブをロードしてください。", "無限ジェットパック", "無限カーゴ容量" }},
            {"ko", new[]{ "게임을 기다리는 중…", "연결 중…", "연결됨", "연결할 수 없음: ", "실시간 스위치", "무한 산소", "무한 투척물", "게임 속도", "단축키 설정", "키를 누르세요…", "사용 중인 키",
              "돈과 광석", "설정", "추가", "날짜와 시간", "일차", "시간", "일차 설정", "시간 설정", "원클릭 강화", "스킬 모두 최대", "도구 강화 최대", "폭약·장비 최대", "터렛 강화 최대",
              "도구 얻기", "모든 도구 얻기", "도구 성능 (실시간)", "위력", "속도", "범위", "사거리", "적용", "이 도구 되돌리기", "모든 도구 되돌리기",
              "개발자 도구", "열기", "다시 읽기", "완료", "바꿀 항목이 없습니다 (이미 최대이거나 없음)", "실패: ",
              "메모리만 수정하며 게임 파일은 건드리지 않습니다. 공정하게 즐기고, 다른 플레이어나 순위표에 피해를 주지 마세요. 가속은 실험 기능입니다.", "{0}일차", "무료 오픈소스입니다. 돈을 내고 받았다면 환불을 요청하세요:", "게임에 연결됨. 로딩이 끝나길 기다리는 중입니다. 메뉴 화면이면 세이브를 불러오세요.", "무한 제트팩", "무한 화물 공간" }},
            {"es", new[]{ "Esperando al juego…", "Conectando…", "Conectado", "No se puede conectar: ", "Interruptores", "Oxígeno infinito", "Objetos arrojables infinitos", "Velocidad del juego", "Asignar tecla", "Pulsa una tecla…", "Tecla en uso",
              "Dinero y mineral", "Fijar", "Añadir", "Día y hora", "Día", "Hora", "Fijar día", "Fijar hora", "Mejoras con un clic", "Habilidades al máximo", "Mejoras de herramienta al máx.", "Cargas y equipo al máx.", "Torretas al máx.",
              "Obtener herramientas", "Obtener todas", "Parámetros de herramienta (en vivo)", "Potencia", "Frecuencia", "Radio", "Alcance", "Aplicar", "Restaurar esta herramienta", "Restaurar todas",
              "DevTools", "Abrir", "Recargar", "Hecho", "Nada que cambiar (ya al máximo / no disponible)", "Error: ",
              "Solo memoria: no se escribe ningún archivo del juego. Juega limpio: no estropees las partidas ajenas ni las clasificaciones. La velocidad es experimental.", "Día {0}", "Gratis y de código abierto. Si pagaste por esto, pide un reembolso:", "Conectado al juego, esperando a que termine de cargar. Si estás en el menú, carga una partida.", "Jetpack infinito", "Carga infinita" }},
            {"pt-BR", new[]{ "Aguardando o jogo…", "Conectando…", "Conectado", "Não foi possível conectar: ", "Opções em tempo real", "Oxigênio infinito", "Arremessáveis infinitos", "Velocidade do jogo", "Definir atalho", "Pressione uma tecla…", "Tecla em uso",
              "Dinheiro e minério", "Definir", "Adicionar", "Dia e hora", "Dia", "Hora", "Definir dia", "Definir hora", "Melhorias com um clique", "Habilidades no máximo", "Melhorias de ferramenta no máx.", "Cargas e equipamento no máx.", "Torres no máx.",
              "Obter ferramentas", "Obter todas", "Atributos da ferramenta (ao vivo)", "Poder", "Taxa", "Raio", "Alcance", "Aplicar", "Restaurar esta ferramenta", "Restaurar todas",
              "DevTools", "Abrir", "Recarregar", "Pronto", "Nada para alterar (já no máximo / indisponível)", "Falha: ",
              "Apenas memória: nenhum arquivo do jogo é alterado. Jogue limpo: não atrapalhe os outros jogadores nem os rankings. A velocidade é experimental.", "Dia {0}", "Gratuito e de código aberto. Se você pagou por isso, peça reembolso:", "Conectado ao jogo, aguardando o carregamento. Se estiver no menu, carregue um save.", "Jetpack infinito", "Carga infinita" }},
            {"fr", new[]{ "En attente du jeu…", "Connexion…", "Connecté", "Connexion impossible : ", "Interrupteurs", "Oxygène infini", "Objets lançables infinis", "Vitesse du jeu", "Définir un raccourci", "Appuyez sur une touche…", "Touche utilisée",
              "Argent et minerai", "Définir", "Ajouter", "Jour et heure", "Jour", "Heure", "Définir le jour", "Définir l'heure", "Améliorations en un clic", "Compétences au max", "Améliorations d'outil au max", "Charges et équipement au max", "Tourelles au max",
              "Obtenir des outils", "Tout obtenir", "Stats de l'outil (en direct)", "Puissance", "Cadence", "Rayon", "Portée", "Appliquer", "Restaurer cet outil", "Tout restaurer",
              "DevTools", "Ouvrir", "Recharger", "Terminé", "Rien à changer (déjà au max / indisponible)", "Échec : ",
              "Mémoire uniquement : aucun fichier du jeu n'est modifié. Jouez fair-play : ne gâchez ni les parties des autres ni les classements. La vitesse est expérimentale.", "Jour {0}", "Gratuit et open source. Si vous avez payé, demandez un remboursement :", "Connecté au jeu, en attente de la fin du chargement. Si vous êtes au menu, chargez une sauvegarde.", "Jetpack infini", "Soute illimitée" }},
            {"de", new[]{ "Warte auf das Spiel…", "Verbinde…", "Verbunden", "Verbindung nicht möglich: ", "Schalter", "Unendlich Sauerstoff", "Unendlich Wurfobjekte", "Spielgeschwindigkeit", "Hotkey festlegen", "Taste drücken…", "Taste belegt",
              "Geld & Erz", "Setzen", "Hinzufügen", "Tag & Uhrzeit", "Tag", "Uhrzeit", "Tag setzen", "Zeit setzen", "Upgrades per Klick", "Alle Fähigkeiten max.", "Werkzeug-Upgrades max.", "Ladungen & Ausrüstung max.", "Geschütz-Upgrades max.",
              "Werkzeuge erhalten", "Alle erhalten", "Werkzeugwerte (live)", "Kraft", "Rate", "Radius", "Reichweite", "Anwenden", "Dieses Werkzeug zurücksetzen", "Alle zurücksetzen",
              "DevTools", "Öffnen", "Neu laden", "Fertig", "Nichts zu ändern (schon max. / nicht verfügbar)", "Fehlgeschlagen: ",
              "Nur Arbeitsspeicher: es werden keine Spieldateien verändert. Bitte fair spielen: nicht anderen das Spiel oder die Bestenlisten verderben. Geschwindigkeit ist experimentell.", "Tag {0}", "Kostenlos und Open Source. Wenn du dafür bezahlt hast, fordere eine Erstattung:", "Mit dem Spiel verbunden, warte auf das Laden. Im Menü bitte einen Spielstand laden.", "Unendlich Jetpack", "Unendlich Laderaum" }},
            {"ru", new[]{ "Ожидание игры…", "Подключение…", "Подключено", "Не удалось подключиться: ", "Переключатели", "Бесконечный кислород", "Бесконечные метательные", "Скорость игры", "Назначить клавишу", "Нажмите клавишу…", "Клавиша занята",
              "Деньги и руда", "Задать", "Добавить", "День и время", "День", "Время", "Задать день", "Задать время", "Улучшения в один клик", "Все навыки на макс.", "Улучшения инструментов на макс.", "Заряды и снаряжение на макс.", "Турели на макс.",
              "Получить инструменты", "Получить все", "Параметры инструмента (вживую)", "Сила", "Скорость", "Радиус", "Дальность", "Применить", "Вернуть этот инструмент", "Вернуть все",
              "DevTools", "Открыть", "Перечитать", "Готово", "Нечего менять (уже максимум / недоступно)", "Ошибка: ",
              "Только память: файлы игры не изменяются. Играйте честно: не портите игру другим и таблицы лидеров. Ускорение — экспериментальная функция.", "День {0}", "Бесплатно и с открытым кодом. Если вы за это заплатили, требуйте возврат:", "Подключено к игре, ждём окончания загрузки. Если вы в меню, загрузите сохранение.", "Бесконечный джетпак", "Бесконечный трюм" }},
        };

        public static void Detect()
        {
            var n = CultureInfo.CurrentUICulture.Name;
            if (n.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                Lang = (n.IndexOf("TW", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("HK", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0) ? "zh-TW" : "zh-CN";
            else
            {
                string pick = null, pre = n.Split('-')[0].ToLowerInvariant();
                foreach (var c in Codes) if (c.Equals(n, StringComparison.OrdinalIgnoreCase)) { pick = c; break; }
                if (pick == null) foreach (var c in Codes) if (c.ToLowerInvariant() == pre) { pick = c; break; }
                if (pick == null) foreach (var c in Codes) if (c.ToLowerInvariant().StartsWith(pre + "-")) { pick = c; break; }
                Lang = pick ?? "en";
            }
        }
        public static bool Known(string code) { return Array.IndexOf(Codes, code) >= 0; }
        public static int Idx() { int i = Array.IndexOf(Codes, Lang); return i < 0 ? 0 : i; }

        public static string S(string key)
        {
            int k = Array.IndexOf(Keys, key); if (k < 0) return key;
            string[] v;
            if (!Tab.TryGetValue(Lang, out v)) v = Tab["en"];
            return k < v.Length ? v[k] : Tab["en"][k];
        }
        public static string Game(string key) { string[] v; return GameNames.N.TryGetValue(key, out v) ? v[Idx()] : key; }
    }
}
