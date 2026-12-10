using System.Collections.Generic;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class PCLocale
    {
        private static readonly Dictionary<string, string> s_zh = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> s_en = new Dictionary<string, string>();

        static PCLocale()
        {
            // Window & Top Bar
            Add("title", "Temple Run — Windows 设置 " + PCConfig.AppVersion + " by " + PCConfig.AppAuthor, "Temple Run — Windows " + PCConfig.AppVersion + " by " + PCConfig.AppAuthor);
            Add("btn_pc_settings", "⚙ 设置(F1)", "⚙ Menu(F1)");
            Add("btn_gamelang_to_zh", "游戏:中文", "Game:ZH");
            Add("btn_gamelang_to_en", "游戏:EN", "Game:EN");
            Add("toast_menu_lang_zh", "PC 菜单已切换为简体中文", "PC Menu switched to Chinese");
            Add("toast_menu_lang_en", "PC Menu switched to English", "PC Menu switched to English");
            Add("toast_game_lang_zh", "游戏内语言已切换为简体中文", "In-Game language switched to Chinese");
            Add("toast_game_lang_en", "游戏内语言已切换为英文 (原版)", "In-Game language switched to English");
            Add("btn_freecam_short", "📷 自由镜头(F2)", "📷 FreeCam(F2)");
            Add("btn_replay_flyin", "↻ 片头", "↻ Intro");
            Add("btn_restart_intro", "↻ 从开头重开", "↻ Restart Intro");
            Add("btn_exit_short", "✕ 退出", "✕ Quit");
            Add("btn_close", "✕ 关闭", "✕ Close");
            Add("on", "开启", "ON");
            Add("off", "关闭", "OFF");

            // 6 Tabs (compact for 540px width)
            Add("tab_0", "显示画质", "Display");
            Add("tab_1", "控制按键", "Controls");
            Add("tab_2", "音频体验", "Audio");
            Add("tab_3", "存档管理", "Saves");
            Add("tab_4", "修改Mod", "Mods");
            Add("tab_5", "系统退出", "System");

            // Tab 0: Display & Graphics
            Add("sec_window", "窗口与分辨率", "Window & Resolution");
            Add("lbl_win_mode", "显示模式", "Display Mode");
            Add("mode_windowed", "窗口化", "Windowed");
            Add("mode_borderless", "无边框全屏", "Borderless");
            Add("mode_fullscreen", "独占全屏", "Fullscreen");
            Add("lbl_res_preset", "常用分辨率预设", "Resolution Presets");
            Add("res_native", "原生桌面 ({0}x{1})", "Desktop ({0}x{1})");
            Add("lbl_aspect", "画面比例模式", "Aspect Ratio");
            Add("aspect_wide", "自适应宽屏 (16:9 / 满屏)", "Adaptive Widescreen");
            Add("aspect_classic", "经典 9:16 居中 (黑边)", "Classic 9:16 Pillarboxed");
            Add("sec_quality", "图形与窗口增强", "Graphics & Window");
            Add("lbl_vsync", "垂直同步 (VSync)", "Vertical Sync (VSync)");
            Add("lbl_fps_cap", "帧率上限", "Frame Rate Cap");
            Add("fps_unlim", "无限制", "Unlimited");
            Add("lbl_msaa", "多重采样抗锯齿 (MSAA)", "Anti-Aliasing (MSAA)");
            Add("msaa_off", "关闭", "Off");
            Add("lbl_aniso", "各向异性过滤", "Anisotropic Filtering");
            Add("lbl_fov", "跑酷视野广角 (FOV): {0}°", "Camera FOV: {0}°");
            Add("lbl_topmost", "窗口始终置顶 (小窗推荐)", "Always on Top");

            // Tab 1: Controls
            Add("sec_input_opts", "操控手感与外设", "Input & Devices");
            Add("lbl_tilt_sens", "左右倾斜灵敏度: {0}x", "Tilt Sensitivity: {0}x");
            Add("lbl_scroll_spd", "商店/成就滚轮速度: {0}x", "Mouse Wheel Speed: {0}x");
            Add("lbl_mouse_swipe", "鼠标左键滑屏手势 (类手机滑动)", "Mouse Drag Swipe Gesture");
            Add("lbl_gamepad", "手柄支持 (Xbox / DirectInput)", "Gamepad Support (XInput)");
            Add("lbl_separate_turn_tilt", "左右转向与倾斜分离 (A/D 转向, Q/E 倾斜)", "Separate Turn & Tilt (A/D Turn, Q/E Tilt)");
            Add("sec_keybinds", "按键绑定", "Key Bindings");
            Add("lbl_key_presets", "一键按键预设:", "Quick Key Presets:");
            Add("preset_0", "默认分离 (WASD+QE)", "Default Split (WASD+QE)");
            Add("preset_1", "经典合体 (转弯兼倾斜)", "Classic Combined (WASD)");
            Add("preset_2", "双手分工 (方向键+AD倾)", "Two-Hand (Arrows+AD)");
            Add("preset_3", "左手单手 (WASD+QE+空格)", "Left-Hand (WASD+QE+Spc)");
            Add("toast_preset_applied", "已应用键位预设: {0}", "Applied key preset: {0}");
            Add("col_action", "跑酷操作", "Action");
            Add("col_primary", "主按键", "Primary");
            Add("col_secondary", "副按键", "Secondary");
            Add("sec_sys_keys", "系统快捷键 (左键改键 / 右键清空)", "System Hotkeys (Click Rebind / Right-Click Clear)");
            Add("key_hint_tip", "左键点击改键 | 按 Esc 取消 | 右键按钮直接清空", "Left-Click Rebind | Esc Cancel | Right-Click Clear");
            Add("press_any_key", "按键...", "Key...");
            Add("press_key_short", "按键...", "Key...");
            Add("rebind_banner", "正在绑定 [{0}] — 请按下任意新键", "Binding [{0}] — Press any key");
            Add("btn_clear_key", "清空 (---)", "Unbind");
            Add("btn_cancel_rebind", "取消 (Esc)", "Cancel (Esc)");
            Add("toast_rebind_cancel", "已取消改键", "Rebinding cancelled");
            Add("toast_key_cleared", "已清空按键: {0}", "Unbound: {0}");
            Add("toast_key_swapped", "已绑定 {0} (原 [{1}] 已清空)", "Bound {0} (cleared duplicate from [{1}])");
            Add("btn_reset_keys", "恢复默认", "Reset");
            Add("btn_reset_section", "恢复默认", "Reset");
            Add("toast_section_reset", "已恢复本模块默认设置", "Module settings restored to defaults");

            // Gameplay key rows (Multi-column)
            Add("row_Jump", "跳跃", "Jump");
            Add("row_Slide", "滑铲", "Slide");
            Add("row_Left_split", "左转", "Turn Left");
            Add("row_Left_comb", "左转 / 左倾", "Turn/Tilt Left");
            Add("row_Right_split", "右转", "Turn Right");
            Add("row_Right_comb", "右转 / 右倾", "Turn/Tilt Right");
            Add("row_TiltLeft", "左倾 (直道)", "Tilt Left");
            Add("row_TiltRight", "右倾 (直道)", "Tilt Right");
            Add("row_AngelWings", "天使之翼", "Angel Wings");

            // System hotkey short labels (2-column)
            Add("sys_Pause", "暂停/恢复", "Pause");
            Add("sys_QuickRestart", "局内重开", "Quick Rst");
            Add("sys_RestartFromIntro", "开头重开", "Intro Rst");
            Add("sys_FreeCamera", "自由镜头", "FreeCam");
            Add("sys_Fullscreen", "全屏切换", "Fullscreen");
            Add("sys_Screenshot", "游戏截图", "Shot");
            Add("sys_OpenMenu", "设置菜单", "PC Menu");
            Add("sys_Mute", "全局静音", "Mute");

            // Action names (for Rebind banner & duplicate notice)
            Add("act_Jump", "跳跃 (主)", "Jump (Primary)");
            Add("act_JumpAlt", "跳跃 (副)", "Jump (Secondary)");
            Add("act_Slide", "滑铲 (主)", "Slide (Primary)");
            Add("act_SlideAlt", "滑铲 (副)", "Slide (Secondary)");
            Add("act_Left", "左转 (主)", "Left (Primary)");
            Add("act_LeftAlt", "左转 (副)", "Left (Secondary)");
            Add("act_Right", "右转 (主)", "Right (Primary)");
            Add("act_RightAlt", "右转 (副)", "Right (Secondary)");
            Add("act_TiltLeft", "左倾 (主)", "Tilt Left (Primary)");
            Add("act_TiltLeftAlt", "左倾 (副)", "Tilt Left (Secondary)");
            Add("act_TiltRight", "右倾 (主)", "Tilt Right (Primary)");
            Add("act_TiltRightAlt", "右倾 (副)", "Tilt Right (Secondary)");
            Add("act_AngelWings", "天使之翼 (主)", "Angel Wings (Primary)");
            Add("act_AngelWingsAlt", "天使之翼 (副)", "Angel Wings (Secondary)");
            Add("act_Pause", "暂停 / 恢复游戏", "Pause / Resume");
            Add("act_QuickRestart", "局内快捷重开", "Quick Restart");
            Add("act_RestartFromIntro", "从神庙开场重开", "Restart Intro Cutscene");
            Add("act_FreeCamera", "切换自由镜头", "Toggle Free Camera");
            Add("act_Fullscreen", "切换全屏 / 窗口", "Toggle Fullscreen");
            Add("act_Screenshot", "游戏截图", "Screenshot");
            Add("act_OpenMenu", "打开 PC 设置菜单", "Open PC Menu");
            Add("act_Mute", "一键全局静音", "Mute All Audio");

            // Tab 2: Audio & UX
            Add("sec_audio", "音频控制", "Audio");
            Add("lbl_music_vol", "背景音乐音量: {0}%", "Music Volume: {0}%");
            Add("lbl_sfx_vol", "游戏音效音量: {0}%", "SFX Volume: {0}%");
            Add("lbl_master_mute", "全局静音 ({0})", "Master Mute ({0})");
            Add("sec_windows_ux", "Windows 桌面体验", "Windows Experience");
            Add("lbl_focus_pause", "切出窗口失焦自动暂停", "Auto-Pause on Focus Loss");
            Add("lbl_bg_mute", "窗口后台时自动静音", "Mute Audio in Background");
            Add("lbl_skip_intro", "自动跳过 8 秒神庙开场运镜", "Skip 8s Intro Fly-In");
            Add("lbl_show_fps", "左上角显示 FPS / 跑速", "Show FPS & Speed HUD");
            Add("lbl_key_hints", "局内底部显示操作提示", "Show Bottom Key Hints");
            Add("lbl_corner_btn", "主菜单/暂停显示 [PC 设置] 浮钮", "Show Corner [PC Menu] Button");
            Add("lbl_menu_lang", "PC 菜单语言 / Menu Language", "PC Menu Language");
            Add("lbl_game_lang", "游戏内语言 / Game Language", "In-Game Language");

            // Tab 3: Save Manager & Tools
            Add("sec_save", "本地便携存档 (exe 同级 saves\\)", "Portable Saves (exe\\saves\\)");
            Add("lbl_stats_line", "金币: {0}  |  最高分: {1}  |  最远: {2}m  |  总局数: {3}",
                                  "Coins: {0}  |  Best: {1}  |  Longest: {2}m  |  Runs: {3}");
            Add("lbl_save_path", "存档目录: {0}", "Saves Folder: {0}");
            Add("lbl_ini_path", "配置文件: {0}", "Config INI: {0}");
            Add("btn_open_save", "打开 saves 目录", "Open saves\\");
            Add("btn_new_slot", "保存为新槽位", "Save New Slot");
            Add("btn_del_cur_save", "删除当前存档", "Delete Active Save");
            Add("sec_slots", "存档槽位管理 (saves\\slots\\)", "Save Slots Manager");
            Add("lbl_no_slots", "暂无已保存槽位，点击上方“保存为新槽位”即可随时备份多个进度。",
                                "No save slots yet. Click 'Save New Slot' above to snapshot your progress.");
            Add("lbl_slot_name", "新槽位名称:", "Slot Label:");
            Add("btn_slot_load", "加载", "Load");
            Add("btn_slot_del", "删除", "Delete");
            Add("sec_tools", "截图与实用工具", "Screenshots & Tools");
            Add("btn_take_shot", "立即截图 ({0})", "Screenshot ({0})");
            Add("btn_open_shots", "打开截图目录", "Open Screenshots");

            // Tab 4: Mod / Trainer
            Add("sec_mod_survival", "生存与辅助修改 (默认全关，仅单机娱乐)", "Survival & Assist Mods (All OFF by default)");
            Add("mod_god", "无敌模式 (免疫障碍物/怪物，坠崖自动救援)", "God Mode (No Death / Auto-Rescue)");
            Add("mod_inf_wings", "无限天使之翼 (随时按 F 复活/无敌)", "Infinite Angel Wings");
            Add("mod_no_stumble", "无绊倒硬直 (撞墙不减速)", "No Stumble");
            Add("mod_auto_turn", "自动转弯辅助 (临近弯道自动转向)", "Auto-Turn Assist");
            Add("sec_mod_physics", "物理速度与即时道具", "Physics & Instant Powerups");
            Add("mod_perm_magnet", "永久磁铁吸金", "Permanent Magnet");
            Add("mod_super_jump", "空中二段跳 (Super Jump)", "Mid-Air Double Jump");
            Add("mod_hyper_coins", "10 倍金币彩蛋倍率", "10x Hyper Coins");
            Add("mod_timescale", "全局时间流速", "Time Scale");
            Add("mod_speedmult", "奔跑速度倍率: {0}x", "Run Speed Multiplier: {0}x");
            Add("btn_boost", "触发冲刺", "Boost");
            Add("btn_megaboost", "超级冲刺", "Mega Boost");
            Add("btn_magnet", "触发磁铁", "Magnet");
            Add("btn_invinc", "触发无敌", "Shield");
            Add("btn_wings", "开启羽翼", "Wings");
            Add("btn_mod_reset", "关闭全部修改", "Reset All Mods");
            Add("sec_mod_econ", "角色解锁与金币修改", "Characters & Economy");
            Add("btn_unlock_all", "解锁全 7 角色 + 满级商店", "Unlock All Characters & Upgrades");
            Add("lbl_switch_char", "快速切换跑酷角色:", "Instant Character Switch:");
            Add("sec_mod_death", "彩蛋与隐藏死法触发 (需在局内)", "Secret Death & Easter Egg Trigger (In-Run)");
            Add("btn_death_unknown", "触发神秘化石结局", "Secret Fossil Death");
            Add("btn_death_burnt", "触发火焰烧焦结局", "Burnt Death");
            Add("btn_death_eaten", "触发恶魔猴吞噬", "Demon Monkey Death");

            // Tab 5: System, Restart & Exit
            Add("sec_restart", "游戏重启与过场控制", "Restart & Cutscene Controls");
            Add("btn_restart_from_intro", "从开头神庙动画重开", "Restart from Temple Intro");
            Add("btn_replay_title", "重播 8 秒航拍片头 (回主菜单)", "Replay 8s Title Fly-In");
            Add("btn_quick_run", "快速重开本局 (跳过神庙门)", "Quick Restart Run");
            Add("btn_enter_freecam", "进入自由镜头 / 拍照模式 ({0})", "Enter Free Camera ({0})");
            Add("sec_guide", "PC 操作速查", "PC Quick Guide");
            Add("guide_text",
                "• 跳跃: W / ↑ / Space    • 滑铲: S / ↓ / Ctrl\n" +
                "• 转弯/倾斜: A / D 或 ← / →    • 天使之翼: F 或双击 Space\n" +
                "• 自由镜头: F2 (随时冻结并鼠标旋转 + WASD/QE 飞行)\n" +
                "• 暂停: Esc / P    • 开头重开: F5    • 全屏: F11    • 截图: F12",
                "• Jump: W / Up / Space    • Slide: S / Down / Ctrl\n" +
                "• Turn/Tilt: A / D or Left / Right    • Wings: F or 2x Space\n" +
                "• Free Camera: F2 (Pause anytime, mouse look + WASD/QE fly)\n" +
                "• Pause: Esc / P    • Intro Restart: F5    • Fullscreen: F11    • Shot: F12");
            Add("sec_diag", "版本与运行环境诊断", "Version & Diagnostics");
            Add("btn_to_mainmenu", "返回主菜单", "Main Menu");
            Add("btn_reset_cfg", "重置 PC 设置", "Reset PC Settings");
            Add("btn_exit_game", "保存并退出游戏", "Save & Exit");

            // Free Camera HUD
            Add("fc_banner", "自由镜头 | 速度:{0} FOV:{1}°", "FreeCam | Spd:{0} FOV:{1}°");
            Add("fc_time_freeze", "时间: 冻结 (T)", "Time: Freeze (T)");
            Add("fc_time_slow", "时间: 0.25x (T)", "Time: 0.25x (T)");
            Add("fc_time_live", "时间: 正常 (T)", "Time: Live (T)");
            Add("fc_btn_hideui", "隐藏UI(H)", "HideUI(H)");
            Add("fc_btn_reset", "复位(R)", "Reset(R)");
            Add("fc_btn_shot", "截图(F12)", "Shot(F12)");
            Add("fc_btn_exit", "退出(F2)", "Exit(F2)");
            Add("fc_help", "左/右键拖动视角(L锁定) | WASD移动 | E/Space上升 Q/C下降 | Shift加速 | 滚轮调速 | Ctrl+滚轮变焦 | T切换时间 | H隐藏UI",
                           "Drag Mouse Look (L Lock) | WASD Move | E/Space Up Q/C Down | Shift Boost | Wheel Speed | Ctrl+Wheel FOV | T Time | H HideUI");

            // Dialogs
            Add("dlg_exit_title", "退出 Temple Run", "Exit Temple Run");
            Add("dlg_exit_body", "确定要保存配置并退出游戏吗？\n正在进行的跑酷会自动保存至 saves\\ 目录。",
                                 "Save settings and exit? Active run progress saves automatically to saves\\.");
            Add("dlg_reset_title", "确认删除当前存档", "Confirm Delete Active Save");
            Add("dlg_reset_body", "此操作将彻底删除 saves\\ 中的当前主存档并重置所有金币、最高分与解锁进度（已创建的槽位不受影响）。确定删除吗？",
                                  "This permanently deletes the active save in saves\\ and resets progress (saved slots are kept). Continue?");
            Add("dlg_delslot_title", "确认删除存档槽位", "Confirm Delete Save Slot");
            Add("dlg_delslot_body", "确定要删除存档槽位 \"{0}\" 吗？此操作无法撤销。",
                                    "Permanently delete save slot \"{0}\"? This cannot be undone.");
            Add("btn_confirm", "确定", "Confirm");
            Add("btn_cancel", "取消", "Cancel");

            // Hints & Toasts
            Add("hint_bar", "左键滑屏 | W/Space 跳 | S/Ctrl 滑 | A/D 转向 | Q/E 倾斜 | F 复活 | F2 镜头 | F1 菜单",
                            "Mouse Swipe | W/Spc Jump | S/Ctrl Slide | A/D Turn | Q/E Tilt | F Wings | F2 Cam | F1 Menu");
            Add("toast_shot", "截图已保存: {0}", "Screenshot saved: {0}");
            Add("toast_slot_saved", "已保存存档槽位: {0}", "Save slot created: {0}");
            Add("toast_slot_loaded", "已加载存档槽位: {0}", "Save slot loaded: {0}");
            Add("toast_slot_deleted", "已删除存档槽位: {0}", "Save slot deleted: {0}");
            Add("toast_reset_ok", "当前主存档已删除并重置", "Active save deleted & reset");
            Add("toast_freecam_on", "已进入自由镜头 (F2 / Esc 退出)", "Free Camera active (F2 / Esc to exit)");
            Add("toast_freecam_off", "已退出自由镜头", "Exited Free Camera");
            Add("toast_restart_intro", "已从神庙逃出开场动画重新开始", "Restarted from Temple Intro cutscene");
            Add("toast_replay_title", "正在重播神庙航拍开场动画", "Replaying Temple fly-in intro");
            Add("toast_mod_updated", "修改已生效", "Mod updated");
            Add("toast_keys_reset", "已恢复默认键位", "Default key bindings restored");
            Add("toast_cfg_reset", "已恢复所有默认设置", "All PC settings restored to defaults");
            Add("toast_mute_on", "已开启全局静音 (M 取消)", "Audio muted (M to unmute)");
            Add("toast_mute_off", "已恢复声音", "Audio unmuted");
            Add("toast_borderless", "已切换至无边框全屏", "Switched to Borderless Fullscreen");
            Add("toast_windowed", "已切换至窗口模式 ({0}x{1})", "Switched to Windowed ({0}x{1})");
            Add("toast_fullscreen", "已切换至独占全屏", "Switched to Exclusive Fullscreen");
            Add("toast_local_stats", "PC 离线版已在当前页面直接展示全部本地统计与成就", "PC edition displays all local stats & objectives directly");
            Add("toast_tweet_shot", "战绩截图已保存至 Screenshots\\{0}", "Run summary screenshot saved to Screenshots\\{0}");
            Add("toast_no_iap", "Windows 离线版不支持内购，可在[修改Mod]页直接测试或通过跑酷获取金币", "Offline Windows edition disables IAP; use Mods tab or earn coins in-game");
            Add("toast_no_save", "暂未找到可备份的存档文件（完成一局游戏或调整角色后会自动生成）", "No active save file yet (finish one run first)");

            // v1.9.4 Gameplay & Localization
            Add("sec_v194", "v1.9.4 中文版新增机制与道具开关", "v1.9.4 Mechanics & Powerup Toggles");
            Add("lbl_enable_saveme", "死亡时弹出 [救我一次] 复活提示", "Enable [Save Me!] Revive Prompt");
            Add("lbl_enable_milestones", "赛道角色里程碑距离提示牌", "Track Character Milestone Markers");
            Add("lbl_spawn_megacoin", "允许生成 大金币 (Mega Coin)", "Spawn Mega Coin Powerup");
            Add("lbl_spawn_magnet", "允许生成 吸金磁铁 (Coin Magnet)", "Spawn Coin Magnet Powerup");
            Add("lbl_spawn_invinc", "允许生成 隐身护盾 (Invisibility)", "Spawn Invisibility Powerup");
            Add("lbl_spawn_boost", "允许生成 极速冲刺 (Boost)", "Spawn Boost Powerup");
            Add("btn_daily_supply", "领取每日神庙补给 (+500 金币 +1 天使之翼)", "Claim Daily Temple Supply (+500 Coins +1 Wing)");
            Add("btn_daily_claimed", "今日神庙补给已领取", "Daily Temple Supply Claimed");
            Add("toast_daily_claimed", "已领取每日补给: +500 金币, +1 天使之翼", "Daily supply claimed: +500 Coins, +1 Angel Wing");

            Add("saveme_title", "救我一次！ (Save Me!)", "Save Me!");
            Add("saveme_desc", "恶魔猴正在逼近…\n在 {0} 秒内立即复活继续奔跑！", "Continue your run right now?\nCountdown: {0}s");
            Add("saveme_cost_free", "本次消耗: 今日首次免费复活", "Cost: Today's Free Revive");
            Add("saveme_cost_wing", "本次消耗: 天使之翼 x1 (剩余 {0})", "Cost: 1 Angel Wing ({0} left)");
            Add("saveme_cost_coins", "本次消耗: {0} 金币", "Cost: {0} Coins");
            Add("saveme_btn_skip", "放弃 (Esc)", "Skip (Esc)");
            Add("saveme_btn_revive", "立即复活 (Space/Enter)", "Save Me! (Space/Enter)");
            Add("toast_saveme_revive", "已使用救我一次复活继续奔跑！", "Revived via Save Me!");

            Add("milestone_ahead", "前方 {1}m 处里程碑: {0}", "Milestone ahead in {1}m: {0}");
            Add("milestone_passed", "已超越 {0} ({1}m) 里程碑！", "Passed {0} milestone ({1}m)!");
            Add("btn_double_coins", "本局金币 x2 (+{0}) [今日剩 {1} 次]", "Double Run Coins x2 (+{0}) [{1} left]");
            Add("toast_doubled_coins", "本局收获已翻倍: 额外 +{0} 金币！", "Run coins doubled: +{0} Bonus Coins!");
        }

        private static void Add(string key, string zh, string en)
        {
            s_zh[key] = zh;
            s_en[key] = en;
        }

        public static string T(PCConfig cfg, string key)
        {
            bool useZh = (cfg == null || cfg.Language == "zh");
            string val;
            if (useZh && s_zh.TryGetValue(key, out val)) return val;
            if (s_en.TryGetValue(key, out val)) return val;
            if (s_zh.TryGetValue(key, out val)) return val;
            return key;
        }

        public static string T(PCConfig cfg, string key, object a0)
        {
            return string.Format(T(cfg, key), a0);
        }

        public static string T(PCConfig cfg, string key, object a0, object a1)
        {
            return string.Format(T(cfg, key), a0, a1);
        }

        public static string T(PCConfig cfg, string key, object a0, object a1, object a2, object a3)
        {
            return string.Format(T(cfg, key), a0, a1, a2, a3);
        }

        public static string FormatKey(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.UpArrow: return "↑ Up";
                case KeyCode.DownArrow: return "↓ Down";
                case KeyCode.LeftArrow: return "← Left";
                case KeyCode.RightArrow: return "→ Right";
                case KeyCode.Return: return "Enter";
                case KeyCode.Space: return "Space";
                case KeyCode.LeftControl: return "L-Ctrl";
                case KeyCode.RightControl: return "R-Ctrl";
                case KeyCode.LeftShift: return "L-Shift";
                case KeyCode.RightShift: return "R-Shift";
                case KeyCode.LeftAlt: return "L-Alt";
                case KeyCode.RightAlt: return "R-Alt";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Backslash: return "\\";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.BackQuote: return "`";
                case KeyCode.None: return "---";
                default:
                    string s = k.ToString();
                    if (s.StartsWith("Alpha") && s.Length == 6) return s.Substring(5);
                    if (s.StartsWith("Keypad") && s.Length > 6) return "Num" + s.Substring(6);
                    return s;
            }
        }
    }
}
