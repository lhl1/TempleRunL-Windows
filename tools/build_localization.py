#!/usr/bin/env python3
"""
Builds Temple Run Windows Edition v1.3.0 Chinese Localization Packs
into dist/TempleRun_Data/Localization/:
  - zh/strings_zh.txt  (Strings.txt + 36 Achievements + static scene UILabels)
  - zh/tr_zh_font.png  (2048x2048 NGUI BMFont glyph atlas, size 64)
  - zh/tr_zh_font.txt  (NGUI BMFont glyph table matching tr_zh_font.png)
  - zh/MainMenu2x.png, zh/egUI_Buttons2x.png, zh/Tutorial.png, zh/InterfaceTexture2x.png
  - scarlett_idol.png  (from Temple Run_schinese v1.9.4)
"""

import json
import os
import UnityPy
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA_DIR = os.path.join(ROOT_DIR, "dist", "TempleRun_Data")
CN_DATA_DIR = r"D:\3DS_MAX\2026120_templerun\Temple-run\Temple Run_schinese\assets\bin\Data"
OUT_DIR = os.path.join(DATA_DIR, "Localization")
ZH_DIR = os.path.join(OUT_DIR, "zh")

FONT_PATH = r"C:\Windows\Fonts\msyhbd.ttc"
if not os.path.exists(FONT_PATH):
    FONT_PATH = r"C:\Windows\Fonts\simhei.ttf"


# ---------------------------------------------------------------------------
# 1. Comprehensive Simplified Chinese Translations (Strings + Achievements + UI)
# ---------------------------------------------------------------------------
STRINGS_ZH = {
    "VersionNumber": "v1.6.1 (PC v1.3.0)",
    "StoreNagTitle": "升级商店",
    "StoreNagDescription": "你收集了不少金币，快去商店强化角色属性，冲击更高分数吧！",
    "StoreNagCancelButton": "暂不前往",
    "StoreNagActionButton": "进入商店",
    "StoreViewHeaderPowerups": "能力强化",
    "StoreViewHeaderUtilities": "实用道具",
    "StoreViewHeaderCharacters": "跑酷角色",
    "StoreViewHeaderWallpapers": "精美壁纸",
    "StoreViewHeaderDisableAds": "移除广告",
    "StoreItemSingleUse": "单次消耗",
    "StoreItemUnlock": "解锁",
    "StoreItemDisableAds": "关闭广告",
    "StoreItemAdsDisabled": "已关闭广告",
    "StoreItemUpgrade": "升级",
    "StoreItemResurrectionWingsPopupTitle": "复活羽翼",
    "StoreItemResurrectionWingsPopupText": "装备复活羽翼后死亡可立即复活。游戏中按 F 或双击空格即可启用，持续 30 秒。",
    "StoreItemPermaWingsPopupTitle": "永恒之翼",
    "StoreItemPermaWingsPopupText": "开局即可使用永恒之翼，在死亡前始终生效，助你立即复活。",
    "StoreItemHeadStartPopupTitle": "开局冲刺",
    "StoreItemHeadStartPopupText": "在游戏开始时使用开局冲刺，直接向前加速飞跃 1,000 米。",
    "StoreItemHeadStartMegaPopupTitle": "超级开局冲刺",
    "StoreItemHeadStartMegaPopupText": "在游戏开始时使用超级冲刺，直接向前加速飞跃 2,500 米。",
    "StoreItemNotEnoughCoinsTitle": "金币不足",
    "StoreItemNotEnoughCoinsText": "当前金币不够购买此项，要查看获取方式吗？",
    "StoreItemDescriptionUnknown": "未知道具",

    "StoreItemCoinBonusLevel0": "解锁 50 金币宝箱道具。",
    "StoreItemCoinBonusLevel1": "大型金币奖励提升至 75。",
    "StoreItemCoinBonusLevel2": "大型金币奖励提升至 100。",
    "StoreItemCoinBonusLevel3": "大型金币奖励提升至 125。",
    "StoreItemCoinBonusLevel4": "大型金币奖励提升至 150。",
    "StoreItemCoinBonusLevel5": "支持自由禁用大型金币。",
    "StoreItemCoinBonusLevel6": "大型金币已升至满级！",
    "StoreItemCoinBonusLevel7": "大型金币已禁用。",

    "StoreItemMagnetLevel0": "解锁金币磁铁吸金道具。",
    "StoreItemMagnetLevel1": "延长金币磁铁持续时间。",
    "StoreItemMagnetLevel2": "磁铁期间金币价值翻倍。",
    "StoreItemMagnetLevel3": "再次延长磁铁持续时间。",
    "StoreItemMagnetLevel4": "磁铁期间金币价值三倍。",
    "StoreItemMagnetLevel5": "支持自由禁用磁铁道具。",
    "StoreItemMagnetLevel6": "金币磁铁已升至满级！",
    "StoreItemMagnetLevel7": "金币磁铁已禁用。",

    "StoreItemInvincibilityLevel0": "解锁隐身护盾道具。",
    "StoreItemInvincibilityLevel1": "延长隐身护盾持续时间。",
    "StoreItemInvincibilityLevel2": "再次延长隐身持续时间。",
    "StoreItemInvincibilityLevel3": "继续延长隐身持续时间。",
    "StoreItemInvincibilityLevel4": "大幅延长隐身持续时间。",
    "StoreItemInvincibilityLevel5": "支持自由禁用隐身道具。",
    "StoreItemInvincibilityLevel6": "隐身护盾已升至满级！",
    "StoreItemInvincibilityLevel7": "隐身护盾已禁用。",

    "StoreItemCoinValueLevel0": "跑过 1500 米后出现双倍金币。",
    "StoreItemCoinValueLevel1": "跑过 1000 米后出现双倍金币。",
    "StoreItemCoinValueLevel2": "跑过 3000 米后出现三倍金币。",
    "StoreItemCoinValueLevel3": "跑过 2500 米后出现三倍金币。",
    "StoreItemCoinValueLevel4": "跑过 2000 米后出现三倍金币。",
    "StoreItemCoinValueLevel5": "金币价值已升至满级！",

    "StoreItemBoostLevel0": "解锁 250 米疾速冲刺道具。",
    "StoreItemBoostLevel1": "冲刺距离提升至 375 米。",
    "StoreItemBoostLevel2": "冲刺距离提升至 500 米。",
    "StoreItemBoostLevel3": "冲刺距离提升至 625 米。",
    "StoreItemBoostLevel4": "冲刺距离提升至 750 米。",
    "StoreItemBoostLevel5": "支持自由禁用冲刺道具。",
    "StoreItemBoostLevel6": "疾速冲刺已升至满级！",
    "StoreItemBoostLevel7": "疾速冲刺已禁用。",

    "StoreItemAngelWingsDescription": "激活后遇险可立即复活。",
    "StoreItemPermaWingsDescription": "本局永久生效的复活羽翼。",
    "StoreItemHeadStartDescription": "开局直接冲刺 1000 米。",
    "StoreItemHeadStartMegaDescription": "开局直接超级冲刺 2500 米。",

    "StoreItemPlayerGuyLevel0": "解锁盖伊·丹杰勒斯，一位普通的探险家。",
    "StoreItemPlayerGuyLevel1": "盖伊·丹杰勒斯，标准的神庙探险家。",
    "StoreItemPlayerGirlLevel0": "解锁斯嘉丽·福克斯，机敏的逃脱大师。",
    "StoreItemPlayerGirlLevel1": "斯嘉丽·福克斯，机敏的逃脱大师。",
    "StoreItemPlayerBigBLevel0": "解锁巴里·伯恩斯，脾气火爆的城市警探。",
    "StoreItemPlayerBigBLevel1": "巴里·伯恩斯，经验老道的城市警探。",
    "StoreItemPlayerChinaLevel0": "解锁卡玛·李，来自东方的疾风飞毛腿。",
    "StoreItemPlayerChinaLevel1": "卡玛·李，速度惊人的东方跑酷高手。",
    "StoreItemPlayerIndiLevel0": "解锁蒙大拿·史密斯，传奇探险大师。",
    "StoreItemPlayerIndiLevel1": "蒙大拿·史密斯，传奇探险大师。",
    "StoreItemPlayerConquistadorLevel0": "解锁弗朗西斯科，身披重甲的征服者。",
    "StoreItemPlayerConquistadorLevel1": "弗朗西斯科，无畏的古代征服者。",
    "StoreItemPlayerFootballLevel0": "解锁扎克·旺德，橄榄球明星。",
    "StoreItemPlayerFootballLevel1": "扎克·旺德，球场明星四分卫。",

    "StoreItemDownloadContentDownloading": "下载中...",
    "StoreItemDownloadContentSaving": "保存中...",
    "StoreItemWallpaperSavedTitle": "壁纸已解锁",
    "StoreItemWallpaperSavedDescription": "PC 版可直接截屏保存壁纸。感谢游玩！",
    "StoreItemDownloadContentFailedTitle": "离线模式",
    "StoreItemDownloadContentFailedDescription": "Windows 离线版无法连接远程壁纸服务器。",
    "StoreItemWallpaperALevel0": "解锁神庙古墙经典壁纸。",
    "StoreItemWallpaperALevel1": "神庙古墙经典壁纸已解锁。",
    "StoreItemWallpaperBLevel0": "解锁主角盖伊主题壁纸。",
    "StoreItemWallpaperBLevel1": "主角盖伊主题壁纸已解锁。",
    "StoreItemWallpaperCLevel0": "解锁恶魔守卫军团壁纸。",
    "StoreItemWallpaperCLevel1": "恶魔守卫军团壁纸已解锁。",
    "StoreItemWallpaperDLevel0": "解锁神庙石刻壁纸。",
    "StoreItemWallpaperDLevel1": "神庙石刻壁纸已解锁。",
    "StoreItemWallpaperELevel0": "解锁遗迹秘境壁纸。",
    "StoreItemWallpaperELevel1": "遗迹秘境壁纸已解锁。",
    "StoreItemDisableAdsLevel0": "移除结算界面广告。",
    "StoreItemDisableAdsLevel1": "广告已全部移除。",

    "StoreItemCurrentlyActive": "当前使用中",
    "StoreItemActivate": "立即装备",
    "StoreItemFullyUpgraded": "已满级",
    "StoreItemEnable": "启用",
    "StoreItemDisable": "禁用",
    "StoreItemDownload": "查看",

    "CoinStoreNagTitle": "获取更多金币？",
    "CoinStoreNagDescription": "Windows 版可在[设置-玩法/存档]领取每日补给，或在跑酷中赚取金币。",
    "CoinStoreNagCancelButton": "暂不需要",
    "CoinStoreNagActionButton": "前往查看",

    "StoreIapViewNoInternetErrorTitle": "Windows 离线版",
    "StoreIapViewNoInternetErrorMessage": "Windows 原生桌面版已禁用手游内购，可在游戏内拾取或通过[每日补给]/[修改Mod]获取金币。",
    "StoreIapViewContactingStore": "正在检查本地商店...",
    "StoreIapViewLoadingProducts": "Windows 离线版无内购项目",
    "StoreIapViewFreeCoins": "{0} 金币",
    "StoreIapViewCoins": "金币",
    "StoreIapViewFreeOffers": "Windows 桌面说明",

    "NewGameTitle": "重新开始",
    "NewGameDescription": "当前这一局的进度将会丢失，确定重新开始吗？",
    "NewGameCancelButton": "取消",
    "NewGameActionButton": "确定",
    "ExitGameTitle": "返回主菜单",
    "ExitGameDescription": "当前这一局的进度将会丢失，确定返回主菜单吗？",
    "ExitGameCancelButton": "取消",
    "ExitGameActionButton": "确定",

    "ReviewRequestTitle": "喜欢神庙逃亡吗？",
    "ReviewRequestBody": "感谢游玩 Windows 原生版 by LHL！",
    "ReviewRequestReviewButton": "好的",
    "ReviewRequestRemindButton": "稍后再说",
    "ReviewRequestDontAskButton": "不再提示",

    "DeathCaptionFossil1": "真是百思不得其解！",
    "DeathCaptionFossil2": "难道跳了一支远古祭祀舞？",
    "DeathCaptionFall1": "失足跌落万丈深渊。",
    "DeathCaptionFall2": "啊啊啊啊啊——！",
    "DeathCaptionFall3": "一失足成千古恨。",
    "DeathCaptionFall4": "早知道我有恐高症了！",
    "DeathCaptionFall5": "前方无路可走...",
    "DeathCaptionFall6": "小心脚下悬崖。",
    "DeathCaptionFall7": "就差那么一丁点！",
    "DeathCaptionFallBigB1": "怎么又掉下去了！",
    "DeathCaptionFallBigB2": "这安全护栏也太不靠谱了！",
    "DeathCaptionFallChina1": "早知如此就该先学轻功！",
    "DeathCaptionFallConq": "再见了世界！",
    "DeathCaptionFallFootball": "幸好戴了头盔！",

    "DeathCaptionWater1": "变成了水怪的美味点心。",
    "DeathCaptionWater2": "开饭时间到！",
    "DeathCaptionWater3": "去和食人鱼共泳了。",
    "DeathCaptionWater4": "水蛇？！我最讨厌蛇了！",
    "DeathCaptionWater5": "咕噜咕噜冒泡泡...",
    "DeathCaptionWater6": "人跑哪儿去了？",
    "DeathCaptionWaterBigB1": "谁把恶魔放出来的？",
    "DeathCaptionWaterBigB2": "只差一点就能抓住了。",
    "DeathCaptionWaterChina1": "水下是不是有什么在看我？",
    "DeathCaptionWaterFootball": "队员落水！",

    "DeathCaptionTree1": "真是热情的拥抱大树！",
    "DeathCaptionTree2": "树干真的很硬...",
    "DeathCaptionTree3": "树里的虫子在打招呼？",
    "DeathCaptionTree4": "全是蚂蚁！为什么非得是蚂蚁？",
    "DeathCaptionTree5": "这下印象深刻了。",
    "DeathCaptionTree6": "这棵树就先留在这里吧。",
    "DeathCaptionTreeBigB1": "谁把树桩种路中间的？",
    "DeathCaptionTreeChina1": "在世上留下了深深的印记。",
    "DeathCaptionTreeConq": "好在头盔保住了。",
    "DeathCaptionTreeFootball": "我需要叫个暂停...",

    "DeathCaptionTreeScenery1": "一对倒霉伙伴...",
    "DeathCaptionTreeScenery2": "介意我在这挂一会儿吗？",
    "DeathCaptionTreeScenery3": "刚才完全没看到这根树枝。",
    "DeathCaptionTreeScenery4": "撞得树比我还疼。",
    "DeathCaptionTreeScenery5": "我的帽子！！！",
    "DeathCaptionTreeScenery6": "没了帽子怎么当探险家！",

    "DeathCaptionSceneryRock1": "看着容易撞着硬...",
    "DeathCaptionSceneryRock2": "幸亏平时头铁！",
    "DeathCaptionSceneryRock3": "连头盔都没扛住这一撞...",

    "DeathCaptionSlide1": "光顾着跑，忘了低头了。",
    "DeathCaptionSlide2": "下次记得滑铲啊！",
    "DeathCaptionSlide3": "鞋子都撞飞了！",
    "DeathCaptionSlide4": "看来得在这卡一会儿了。",
    "DeathCaptionSlide5": "别盯着我的腿看！",
    "DeathCaptionSlideBigB1": "早知道换双漂亮袜子了。",
    "DeathCaptionSlideChina1": "该回去练练柔韧性了。",

    "DeathCaptionLedge1": "走路记得看脚下...",
    "DeathCaptionLedge2": "神庙路面湿滑，小心磕绊。",

    "DeathCaptionBurnt1": "嗯，香脆烤探险家。",
    "DeathCaptionBurnt2": "闻起来像焦面包。",
    "DeathCaptionBurnt3": "这下发型彻底焦了。",
    "DeathCaptionBurnt4": "这衣服昨天才刚干洗过！",
    "DeathCaptionBurntConq": "警告：铁甲并不防火。",

    "DeathCaptionEaten1": "成了恶魔猴的美餐。",
    "DeathCaptionEaten2": "最喜欢早餐吃探险家了。",
    "DeathCaptionEaten3": "嘎嘣脆，嚼劲十足！",
    "DeathCaptionEaten4": "就在终点线前被擒抱了！",
    "DeathCaptionEatenConq": "这只猎物带了铁壳！",
    "DeathCaptionEatenFootball": "完美擒抱！",

    "DeathCaptionTangle1": "浑身被藤蔓缠住了...",
    "DeathCaptionTangle2": "抓到你啦！",
    "DeathCaptionTangle3": "鞋带没系好最容易绊倒。",
    "DeathCaptionTangle4": "我有种不祥的预感...",
    "DeathCaptionTangle5": "要是带了打火机就好了...",
    "DeathCaptionTangleBigB1": "我的退休生活可不是这样设想的。",
    "DeathCaptionTangleBigB2": "这堆骷髅头哪儿来的？",
    "DeathCaptionTangleChina1": "这树根也太不讲卫生了！",
    "DeathCaptionTangleConq": "看上去简直像赫尔南叔叔！",

    "OptionsMusicLabel": "背景音乐",
    "OptionsSoundLabel": "游戏音效",
    "OptionsTutorialLabel": "新手教程",
}

ACHIEVEMENTS_ZH = {
    "distance500": ("初出茅庐", "单局奔跑 500 米", "已跑完 500 米"),
    "coins100": ("零花小钱", "单局收集 100 金币", "已收集 100 金币"),
    "score25000": ("遗迹旅者", "单局达到 25,000 分", "已达成 25,000 分"),
    "distance1000": ("疾风短跑", "单局奔跑 1,000 米", "已跑完 1,000 米"),
    "distance500NoCoins": ("苦行僧", "500 米内不吃任何金币", "500 米零金币达成"),
    "coins250": ("储蓄罐", "单局收集 250 金币", "已收集 250 金币"),
    "score50000": ("寻宝猎人", "单局达到 50,000 分", "已达成 50,000 分"),
    "totemFull": ("能量爆发", "蓄满 4 次加分能量槽", "已蓄满 4 次能量槽"),
    "distance2500": ("田径健将", "单局奔跑 2,500 米", "已跑完 2,500 米"),
    "coins500": ("一笔横财", "单局收集 500 金币", "已收集 500 金币"),
    "resurrection": ("浴火重生", "死亡后成功复活一次", "已复活重生"),
    "upgrade1": ("基础强化", "全能力升至 1 级", "全能力 1 级达成"),
    "score100000": ("挥金如土", "单局达到 100,000 分", "已达成 100,000 分"),
    "coins750": ("发薪之日", "单局收集 750 金币", "已收集 750 金币"),
    "headstart": ("先发制人", "使用一次开局冲刺", "已使用开局冲刺"),
    "notrip2500": ("稳如泰山", "无绊倒奔跑 2,500 米", "2,500 米无绊倒达成"),
    "distance1000NoCoins": ("对金过敏", "1,000 米内不吃任何金币", "1,000 米零金币达成"),
    "distance5000": ("五公里跑者", "单局奔跑 5,000 米", "已跑完 5,000 米"),
    "notrip5000": ("绝不失足", "无绊倒奔跑 5,000 米", "5,000 米无绊倒达成"),
    "score250000": ("二十五万俱", "单局达到 250,000 分", "已达成 250,000 分"),
    "resurrection2": ("双重复活", "单局内连续复活两次", "单局双重复活达成"),
    "coins1000": ("钱袋满满", "单局收集 1,000 金币", "已收集 1,000 金币"),
    "score500000": ("半百万俱乐部", "单局达到 500,000 分", "已达成 500,000 分"),
    "upgrade5": ("超级强化", "全能力升至 5 级", "全能力 5 级达成"),
    "character2": ("黄金搭档", "解锁 2 名角色", "已解锁 2 名角色"),
    "score1000000": ("百万富翁", "单局突破 1,000,000 分", "突破百万分达成"),
    "coins2500": ("金库大亨", "单局收集 2,500 金币", "已收集 2,500 金币"),
    "character4": ("神奇四侠", "解锁 4 名角色", "已解锁 4 名角色"),
    "wallpaper3": ("装潢大师", "解锁 3 张精美壁纸", "已解锁 3 张壁纸"),
    "character6": ("六人全齐", "解锁 6 名角色", "已解锁 6 名角色"),
    "distance10000": ("万米长跑王", "单局奔跑 10,000 米", "已跑完 10,000 米"),
    "coins5000": ("诺克斯金库", "单局收集 5,000 金币", "已收集 5,000 金币"),
    "score2500000": ("两百五十万", "单局达到 2,500,000 分", "已达成 2,500,000 分"),
    "score5000000": ("五百万神话", "单局达到 5,000,000 分", "已达成 5,000,000 分"),
    "score1000000nopowers": ("斯巴达勇士", "不用道具突破 100 万分", "无道具百万达成"),
    "score10000000": ("千万分传奇", "单局达到 10,000,000 分", "已达成千万神迹"),
    "lifetimeGames1000": ("神庙常客", "累计游玩超过 1,000 局", "累计千局达成"),
    "lifetimeCoins100000": ("初级矿工", "累计收集 100,000 金币", "十万金币达成"),
    "lifetimeMeters100000": ("马拉松专家", "累计奔跑 100,000 米", "十万米达成"),
    "lifetimeGames5000": ("职业跑酷手", "累计游玩超过 5,000 局", "五千局达成"),
    "lifetimeCoins500000": ("黄金矿主", "累计收集 500,000 金币", "五十万金币达成"),
    "lifetimeMeters1000000": ("环球跑者", "累计奔跑 1,000,000 米", "百万米达成"),
    "magnets5": ("磁力采集", "单局拾取 5 个磁铁", "5 个磁铁达成"),
    "coinBonuses5": ("财源滚滚", "单局拾取 5 个金币奖励", "5 个金币奖励达成"),
    "invisibilityBonuses5": ("隐形大师", "单局拾取 5 个隐身护盾", "5 个隐身达成"),
    "boosts5": ("助推专家", "单局拾取 5 个冲刺", "5 个冲刺达成"),
    "magnets10": ("吸金狂人", "单局拾取 10 个磁铁", "10 个磁铁达成"),
    "coinBonuses10": ("黄金风暴", "单局拾取 10 个金币奖励", "10 个金币奖励达成"),
    "invisibilityBonuses10": ("坚不可摧", "单局拾取 10 个隐身", "10 个隐身达成"),
    "boosts10": ("极速恶魔", "单局拾取 10 个冲刺", "10 个冲刺达成"),
    "magnets20": ("万金引力", "单局拾取 20 个磁铁", "20 个磁铁达成"),
    "coinBonuses20": ("点金之神", "单局拾取 20 个金币奖励", "20 个金币奖励达成"),
    "invisibilityBonuses20": ("绝对无敌", "单局拾取 20 个隐身", "20 个隐身达成"),
    "boosts20": ("人体火箭", "单局拾取 20 个冲刺", "20 个冲刺达成"),
    "lifetimeGames10000": ("超级跑神", "累计游玩超过 10,000 局", "万局达成"),
    "lifetimeCoins1000000": ("点石成金", "累计收集 1,000,000 金币", "百万金币达成"),
    "lifetimeMeters10000000": ("无尽之巅", "累计奔跑 10,000,000 米", "千万米达成"),
    "glitch": ("隐藏彩蛋", "发现隐藏故障！", "原来你开了修改器 :-)"),
}

STATIC_UI_ZH = {
    "Score:": "本局得分:",
    "Distance:": "奔跑距离:",
    "Coins:": "获得金币:",
    "Multiplier:": "分数倍率:",
    "Next Objective:": "下个目标:",
    "Music": "背景音乐",
    "Sound": "游戏音效",
    "Tutorial": "新手教程",
    "Sensitivity": "灵敏度",
    "Single Run": "单局纪录",
    "Highest Score:": "最高得分:",
    "Longest Run:": "最远距离:",
    "Most Coins:": "单局最多金币:",
    "Lifetime": "生涯累计",
    "Total Games:": "累计局数:",
    "Total Distance:": "累计距离:",
    "Total Coins:": "累计金币:",
    "POWERUPS": "能力强化",
    "UTILITIES": "实用道具",
    "CHARACTERS": "跑酷角色",
    "WALLPAPERS": "精美壁纸",
    "DISABLE ADS": "移除广告",
    "UPGRADE": "升级",
    "UNLOCK": "解锁",
    "SINGLE USE": "单次使用",
    "ACTIVATE": "激活",
    "CURRENTLY ACTIVE": "使用中",
    "FULLY UPGRADED": "已满级",
    "ENABLE": "启用",
    "DISABLE": "禁用",
    "DOWNLOAD": "下载",
    "Loading...": "Windows 离线版无内购",
    "Coming Soon!": "敬请期待",
    "Cancel": "取消",
    "No": "取消",
    "Yes": "确定",
    "Ok": "确定",
    "OK": "确定",
    "ON": "开",
    "OFF": "关",
}


def find_en_atlas_data():
    env = UnityPy.load(DATA_DIR)
    tex_map = {}
    json_map = {}
    for obj in env.objects:
        if obj.type.name == "Texture2D":
            d = obj.read()
            if d.m_Name in ["MainMenu2x", "egUI_Buttons2x", "Tutorial", "InterfaceTexture2x"]:
                tex_map[d.m_Name] = d.image.convert("RGBA")
        elif obj.type.name == "TextAsset":
            d = obj.read()
            if d.m_Name in ["MainMenu2x", "egUI_Buttons2x", "Tutorial", "InterfaceTexture2x"]:
                txt = d.m_Script if isinstance(d.m_Script, str) else d.m_Script.decode("utf-8", "ignore")
                json_map[d.m_Name] = json.loads(txt)
    return tex_map, json_map


def find_cn_donor_sprites():
    env = UnityPy.load(CN_DATA_DIR)
    cn_tex = None
    cn_json = None
    for obj in env.objects:
        if obj.type.name == "Texture2D":
            d = obj.read()
            if d.m_Name == "egUI_Buttons2x" and d.m_Width == 2048:
                cn_tex = d.image.convert("RGBA")
        elif obj.type.name == "TextAsset":
            d = obj.read()
            if d.m_Name == "egUI_Buttons2x":
                txt = d.m_Script if isinstance(d.m_Script, str) else d.m_Script.decode("utf-8", "ignore")
                cn_json = json.loads(txt)
    return cn_tex, cn_json


def draw_outlined_text(draw, box, text, font, fill_col, outline_col=(24, 16, 8, 255), outline_px=3, max_size=None):
    bx, by, bw, bh = box
    cx = bx + bw // 2
    cy = by + bh // 2

    # Shrink font cleanly if wider than 90% box width
    cur_font = font
    if max_size is not None:
        sz = max_size
        while sz >= 16:
            f = ImageFont.truetype(FONT_PATH, sz)
            l, t, r, b = draw.textbbox((0, 0), text, font=f)
            if (r - l) <= bw * 0.90 and (b - t) <= bh * 0.84:
                cur_font = f
                break
            sz -= 2

    l, t, r, b = draw.textbbox((0, 0), text, font=cur_font)
    tw, th = r - l, b - t
    tx = cx - tw // 2 - l
    ty = cy - th // 2 - t

    if outline_px > 0:
        for dx in range(-outline_px, outline_px + 1):
            for dy in range(-outline_px, outline_px + 1):
                if dx * dx + dy * dy <= outline_px * outline_px + 1:
                    draw.text((tx + dx, ty + dy), text, font=cur_font, fill=outline_col)
    draw.text((tx, ty), text, font=cur_font, fill=fill_col)


def draw_shadowed_text(draw, box, text, font, fill_col, shadow_col=(18, 12, 6, 220), shadow_offset=(3, 3), outline_px=2, outline_col=(20, 14, 6, 200), max_size=None):
    bx, by, bw, bh = box
    cx = bx + bw // 2
    cy = by + bh // 2
    cur_font = font
    if max_size is not None:
        sz = max_size
        while sz >= 16:
            f = ImageFont.truetype(FONT_PATH, sz)
            l, t, r, b = draw.textbbox((0, 0), text, font=f)
            if (r - l) <= bw * 0.92 and (b - t) <= bh * 0.85:
                cur_font = f
                break
            sz -= 2
    l, t, r, b = draw.textbbox((0, 0), text, font=cur_font)
    tx = cx - (r - l) // 2 - l
    ty = cy - (b - t) // 2 - t

    if shadow_offset != (0, 0):
        draw.text((tx + shadow_offset[0], ty + shadow_offset[1]), text, font=cur_font, fill=shadow_col)
    if outline_px > 0:
        for dx in range(-outline_px, outline_px + 1):
            for dy in range(-outline_px, outline_px + 1):
                if dx != 0 or dy != 0:
                    draw.text((tx + dx, ty + dy), text, font=cur_font, fill=outline_col)
    draw.text((tx, ty), text, font=cur_font, fill=fill_col)


def keep_orange_arrow_only(img, x, y, w, h, extra_keep_y_min=None):
    """Preserves pure orange arrow pixels (and optional phone icons below y) while clearing cream/black English text."""
    px = img.load()
    for yy in range(y, y + h):
        if extra_keep_y_min is not None and yy >= extra_keep_y_min:
            continue
        for xx in range(x, x + w):
            r, g, b, a = px[xx, yy]
            if a == 0:
                continue
            # Pure orange arrow has very low Blue (B < 55) and warm high R > 180
            is_orange = (r >= 180 and b <= 55 and (r - b) >= 135)
            if not is_orange:
                px[xx, yy] = (0, 0, 0, 0)


def clear_rect(img, x, y, w, h):
    blank = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    img.paste(blank, (x, y))


def keep_only_wings_and_draw(img, frame, text, draw, f_size, fill_col, wing_w=72):
    fx, fy, fw, fh = frame["x"], frame["y"], frame["w"], frame["h"]
    # Clear center region between left/right wings so wings remain untouched!
    cx1 = fx + wing_w
    cw = max(10, fw - wing_w * 2)
    clear_rect(img, cx1, fy, cw, fh)
    draw_shadowed_text(
        draw, (fx + 40, fy, fw - 80, fh), text,
        ImageFont.truetype(FONT_PATH, f_size),
        fill_col=fill_col,
        outline_px=2,
        outline_col=(48, 30, 6, 255),
        shadow_offset=(2, 2),
        shadow_col=(0, 0, 0, 210),
        max_size=f_size,
    )


def build_strings_file():
    out_path = os.path.join(ZH_DIR, "strings_zh.txt")
    lines = []
    all_chars = set()

    def add_line(k, v):
        clean_v = v.replace("\r\n", "\\n").replace("\n", "\\n")
        lines.append(f"{k}={clean_v}")
        all_chars.update(v)

    for k, v in STRINGS_ZH.items():
        add_line(k, v)

    for aid, (name, pre, post) in ACHIEVEMENTS_ZH.items():
        add_line(f"ach_{aid}_name", name)
        add_line(f"ach_{aid}_pre", pre)
        add_line(f"ach_{aid}_post", post)

    for k, v in STATIC_UI_ZH.items():
        add_line(f"ui_{k}", v)

    # Extra characters used dynamically (digits, UI badges, percentages, meters)
    extra = (
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"
        "0123456789.,:;!?+-*/=()[]{}<>%@#$&_/'\"\\| "
        "：，。！？、；“”‘’（）【】—…·×米秒分金币倍级第局"
        "神庙逃亡作者版本号简体中文英文切换确认取消保存加载删除"
    )
    all_chars.update(extra)
    # Also include 32..126 ASCII cleanly
    for cp in range(32, 127):
        all_chars.add(chr(cp))

    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print(f"Wrote strings_zh.txt ({len(lines)} keys, {len(all_chars)} unique glyphs)")
    return sorted([c for c in all_chars if ord(c) >= 32])


def build_zh_bmfont(chars):
    atlas_w, atlas_h = 2048, 2048
    cell_size = 64
    base_line = 52
    font_px = 46

    font = ImageFont.truetype(FONT_PATH, font_px)
    img = Image.new("RGBA", (atlas_w, atlas_h), (255, 255, 255, 0))
    draw = ImageDraw.Draw(img)

    # Draw crisp white glyph alpha on RGB=255 so NGUI vertex color tints cleanly!
    entries = []
    cols = atlas_w // cell_size
    for idx, ch in enumerate(chars):
        col = idx % cols
        row = idx // cols
        if row * cell_size + cell_size > atlas_h:
            raise RuntimeError("Font atlas overflowed 2048x2048!")
        gx = col * cell_size + 2
        gy = row * cell_size + 2
        max_cell = cell_size - 4

        if ch == " ":
            entries.append((ord(ch), 0, 0, 1, 1, 0, 0, 18))
            continue

        l, t, r, b = draw.textbbox((0, 0), ch, font=font)
        gw = max(1, r - l)
        gh = max(1, b - t)
        if gw > max_cell or gh > max_cell:
            gw = min(gw, max_cell)
            gh = min(gh, max_cell)

        # Render glyph onto small temp mask to get clean white-RGB alpha
        tmp = Image.new("L", (cell_size, cell_size), 0)
        td = ImageDraw.Draw(tmp)
        td.text((-l, -t), ch, font=font, fill=255)
        crop_a = tmp.crop((0, 0, gw, gh))
        white_patch = Image.new("RGBA", (gw, gh), (255, 255, 255, 255))
        white_patch.putalpha(crop_a)
        img.paste(white_patch, (gx, gy), crop_a)

        adv = max(gw + 3, int(round(font.getlength(ch))))
        ox = max(0, l)
        oy = max(0, t)
        entries.append((ord(ch), gx, gy, gw, gh, ox, oy, adv))

    png_path = os.path.join(ZH_DIR, "tr_zh_font.png")
    txt_path = os.path.join(ZH_DIR, "tr_zh_font.txt")
    img.save(png_path)
    with open(txt_path, "w", encoding="utf-8") as f:
        f.write(f"{cell_size},{base_line},{atlas_w},{atlas_h}\n")
        for cp, gx, gy, gw, gh, ox, oy, adv in entries:
            f.write(f"{cp},{gx},{gy},{gw},{gh},{ox},{oy},{adv}\n")
    print(f"Built tr_zh_font.png/.txt with {len(entries)} glyphs")


def build_localized_atlases():
    tex_map, json_map = find_en_atlas_data()
    cn_tex, cn_json = find_cn_donor_sprites()

    # 1. Extract Scarlett Idol portrait from CN v1.9.4 egUI_Buttons2x
    if cn_tex is not None and cn_json is not None and "Scarlett_gdpr_age_gate.png" in cn_json["frames"]:
        fr = cn_json["frames"]["Scarlett_gdpr_age_gate.png"]["frame"]
        scarlett = cn_tex.crop((fr["x"], fr["y"], fr["x"] + fr["w"], fr["y"] + fr["h"]))
        scarlett.save(os.path.join(OUT_DIR, "scarlett_idol.png"))
        print("Extracted scarlett_idol.png", scarlett.size)

    # Blank wide parchment ribbon from CN v1.9.4 (535x118)
    blank_ribbon = None
    if cn_tex is not None and cn_json is not None and "ribbon_button_wide.png" in cn_json["frames"]:
        fr = cn_json["frames"]["ribbon_button_wide.png"]["frame"]
        blank_ribbon = cn_tex.crop((fr["x"], fr["y"], fr["x"] + fr["w"], fr["y"] + fr["h"])).resize((540, 128), Image.LANCZOS)

    # 2. Localize MainMenu2x.png (preserving Golden Idol in middle of mainMenuIdol@2x & Logo!)
    mm_img = tex_map["MainMenu2x"].copy()
    mm_frames = json_map["MainMenu2x"]["frames"]
    mm_draw = ImageDraw.Draw(mm_img)

    # mainMenuIdol@2x: {'x': 2, 'y': 388, 'w': 240, 'h': 272}
    # Top caption (~y+0..y+78): "TAKE THE IDOL IF YOU DARE!"
    # Golden Idol (~y+78..y+194): PRESERVE!
    # Bottom button (~y+194..y+272): "PLAY!"
    if "mainMenuIdol@2x.png" in mm_frames:
        fr = mm_frames["mainMenuIdol@2x.png"]["frame"]
        fx, fy, fw, fh = fr["x"], fr["y"], fr["w"], fr["h"]
        # Clear top band, bottom band, AND side margins beside the Golden Idol where red/black edge pixels linger
        clear_rect(mm_img, fx, fy, fw, 74)
        clear_rect(mm_img, fx, fy + 195, fw, fh - 195)
        clear_rect(mm_img, fx, fy + 74, 54, 121)
        clear_rect(mm_img, fx + 184, fy + 74, fw - 184, 121)
        draw_outlined_text(
            mm_draw, (fx, fy + 6, fw, 66), "有胆就来夺神像!",
            ImageFont.truetype(FONT_PATH, 28),
            fill_col=(245, 110, 28, 255), outline_col=(22, 10, 4, 255), outline_px=3, max_size=28
        )
        draw_outlined_text(
            mm_draw, (fx, fy + 198, fw, fh - 202), "开始游戏!",
            ImageFont.truetype(FONT_PATH, 46),
            fill_col=(246, 98, 26, 255), outline_col=(20, 8, 2, 255), outline_px=4, max_size=46
        )

    cream = (255, 248, 214, 255)
    mm_buttons = {
        "mainMenuAchievements@2x.png": ("目标任务", 42),
        "mainMenuStore@2x.png": ("道具商店", 42),
        "mainMenuLeaderboards@2x.png": ("数据统计", 42),
        "mainMenuOptions@2x.png": ("游戏设置", 42),
        "moreCoins.png": ("更多金币", 42),
        "freeCoins.png": ("免费金币", 42),
        "mainMenuMoreGames@2x.png": ("更多游戏", 42),
    }
    for sname, (zhtxt, fsz) in mm_buttons.items():
        if sname in mm_frames:
            fr = mm_frames[sname]["frame"]
            clear_rect(mm_img, fr["x"], fr["y"], fr["w"], fr["h"])
            draw_shadowed_text(
                mm_draw, (fr["x"], fr["y"], fr["w"], fr["h"]), zhtxt,
                ImageFont.truetype(FONT_PATH, fsz), fill_col=cream,
                outline_px=2, outline_col=(48, 36, 12, 200), shadow_offset=(3, 4), shadow_col=(18, 12, 4, 200),
                max_size=fsz
            )
    mm_img.save(os.path.join(ZH_DIR, "MainMenu2x.png"))
    print("Built zh/MainMenu2x.png")

    # 3. Localize egUI_Buttons2x.png
    eg_img = tex_map["egUI_Buttons2x"].copy()
    eg_frames = json_map["egUI_Buttons2x"]["frames"]
    eg_draw = ImageDraw.Draw(eg_img)

    ribbon_buttons = {
        "endGamePlayAgainButton@2x.png": "再来一局",
        "endGameMainMenuButton@2x.png": "返回主菜单",
        "achievementsNextButton@2x.png": "下一步",
        "pausedNewGameButton@2x.png": "重新开始",
        "pausedResumeButton@2x.png": "继续游戏",
        "storeBackButton@2x.png": "返  回",
        "storeGetCoinsButton@2x.png": "获取更多金币",
    }
    for sname, zhtxt in ribbon_buttons.items():
        if sname in eg_frames and blank_ribbon is not None:
            fr = eg_frames[sname]["frame"]
            eg_img.paste(blank_ribbon, (fr["x"], fr["y"]))
            draw_shadowed_text(
                eg_draw, (fr["x"] + 30, fr["y"] + 8, fr["w"] - 60, fr["h"] - 20), zhtxt,
                ImageFont.truetype(FONT_PATH, 46), fill_col=(42, 28, 14, 255),
                outline_px=0, shadow_offset=(1, 1), shadow_col=(235, 220, 180, 180), max_size=46
            )

    headers = {
        "pausedHeader@2x.png": ("游戏暂停", 52, 74),
        "optionsHeader@2x.png": ("游戏设置", 48, 74),
        "achievementsHeader@2x.png": ("目标任务", 48, 74),
        "statsHeader@2x.png": ("数据统计", 46, 86),
        "storeHeader@2x.png": ("道具商店", 48, 72),
    }
    gold_fill = (255, 238, 168, 255)
    for sname, (zhtxt, fsz, ww) in headers.items():
        if sname in eg_frames:
            keep_only_wings_and_draw(eg_img, eg_frames[sname]["frame"], zhtxt, eg_draw, fsz, gold_fill, wing_w=ww)

    # Toggle words "on.png" / "off.png"
    if "on.png" in eg_frames:
        fr = eg_frames["on.png"]["frame"]
        clear_rect(eg_img, fr["x"], fr["y"], fr["w"], fr["h"])
        draw_shadowed_text(eg_draw, (fr["x"], fr["y"], fr["w"], fr["h"]), "开",
                           ImageFont.truetype(FONT_PATH, 22), fill_col=(255, 255, 255, 255),
                           outline_px=1, outline_col=(20, 20, 20, 220), shadow_offset=(1, 1), max_size=22)
    if "off.png" in eg_frames:
        fr = eg_frames["off.png"]["frame"]
        clear_rect(eg_img, fr["x"], fr["y"], fr["w"], fr["h"])
        draw_shadowed_text(eg_draw, (fr["x"], fr["y"], fr["w"], fr["h"]), "关",
                           ImageFont.truetype(FONT_PATH, 22), fill_col=(235, 235, 235, 255),
                           outline_px=1, outline_col=(20, 20, 20, 220), shadow_offset=(1, 1), max_size=22)

    eg_img.save(os.path.join(ZH_DIR, "egUI_Buttons2x.png"))
    print("Built zh/egUI_Buttons2x.png")

    # 4. Localize Tutorial.png (preserving orange arrows & phone silhouettes!)
    tut_img = tex_map["Tutorial"].copy()
    tut_frames = json_map["Tutorial"]["frames"]
    tut_draw = ImageDraw.Draw(tut_img)

    # instructionsTurn: {'x': 2, 'y': 2, 'w': 460, 'h': 258}
    # Keep orange horizontal double-arrow roughly across y+66..y+200; top label above arrow & middle word
    if "instructionsTurn.png" in tut_frames:
        fr = tut_frames["instructionsTurn.png"]["frame"]
        fx, fy, fw, fh = fr["x"], fr["y"], fr["w"], fr["h"]
        keep_orange_arrow_only(tut_img, fx, fy, fw, fh)
        draw_outlined_text(tut_draw, (fx, fy + 6, fw, 68), "滑动屏幕", ImageFont.truetype(FONT_PATH, 46), cream, (20, 12, 4, 255), 3, 46)
        draw_outlined_text(tut_draw, (fx, fy + 184, fw, 68), "转 弯", ImageFont.truetype(FONT_PATH, 46), cream, (20, 12, 4, 255), 3, 46)

    if "instructionsTilt.png" in tut_frames:
        fr = tut_frames["instructionsTilt.png"]["frame"]
        clear_rect(tut_img, fr["x"], fr["y"], fr["w"], fr["h"])
        draw_outlined_text(tut_draw, (fr["x"], fr["y"], fr["w"], fr["h"]), "倾斜身体收集金币", ImageFont.truetype(FONT_PATH, 38), cream, (20, 12, 4, 255), 3, 38)

    if "instructionsJump.png" in tut_frames:
        fr = tut_frames["instructionsJump.png"]["frame"]
        fx, fy, fw, fh = fr["x"], fr["y"], fr["w"], fr["h"]
        keep_orange_arrow_only(tut_img, fx, fy, fw, fh, extra_keep_y_min=fy + 340)
        draw_outlined_text(tut_draw, (fx, fy + 245, fw, 90), "上滑跳跃", ImageFont.truetype(FONT_PATH, 50), cream, (20, 12, 4, 255), 4, 50)

    if "instructionsSlide.png" in tut_frames:
        fr = tut_frames["instructionsSlide.png"]["frame"]
        fx, fy, fw, fh = fr["x"], fr["y"], fr["w"], fr["h"]
        keep_orange_arrow_only(tut_img, fx, fy, fw, fh)
        draw_outlined_text(tut_draw, (fx, fy + 18, fw, 100), "下滑滑铲", ImageFont.truetype(FONT_PATH, 50), cream, (20, 12, 4, 255), 4, 50)

    if "instructionsFinished.png" in tut_frames:
        fr = tut_frames["instructionsFinished.png"]["frame"]
        fx, fy, fw, fh = fr["x"], fr["y"], fr["w"], fr["h"]
        clear_rect(tut_img, fx, fy, fw, fh)
        draw_outlined_text(tut_draw, (fx, fy + 20, fw, 90), "准备就绪!", ImageFont.truetype(FONT_PATH, 52), cream, (20, 12, 4, 255), 4, 52)
        draw_outlined_text(tut_draw, (fx, fy + 135, fw, 90), "祝你好运!", ImageFont.truetype(FONT_PATH, 52), cream, (20, 12, 4, 255), 4, 52)

    if "instructionsMeter.png" in tut_frames:
        fr = tut_frames["instructionsMeter.png"]["frame"]
        fx, fy, fw, fh = fr["x"], fr["y"], fr["w"], fr["h"]
        keep_orange_arrow_only(tut_img, fx, fy, fw, fh)
        draw_outlined_text(tut_draw, (fx + 100, fy + 18, fw - 110, 74), "蓄满左侧", ImageFont.truetype(FONT_PATH, 38), cream, (20, 12, 4, 255), 3, 38)
        draw_outlined_text(tut_draw, (fx + 50, fy + 115, fw - 60, 88), "能量槽得奖励分!", ImageFont.truetype(FONT_PATH, 38), cream, (20, 12, 4, 255), 3, 38)

    tut_img.save(os.path.join(ZH_DIR, "Tutorial.png"))
    print("Built zh/Tutorial.png")

    # 5. Localize InterfaceTexture2x.png ("HIGH SCORE!", "TRY AGAIN!", "NICE JOB!")
    if_img = tex_map["InterfaceTexture2x"].copy()
    if_frames = json_map["InterfaceTexture2x"]["frames"]
    if_draw = ImageDraw.Draw(if_img)

    if_msgs = {
        "messageHighScore.png": ("刷新最高分!", (255, 224, 92, 255)),
        "messageTryAgain.png": ("再接再厉!", cream),
        "messageNiceJob.png": ("干得漂亮!", cream),
    }
    for sname, (zhtxt, col) in if_msgs.items():
        if sname in if_frames:
            fr = if_frames[sname]["frame"]
            clear_rect(if_img, fr["x"], fr["y"], fr["w"], fr["h"])
            draw_outlined_text(
                if_draw, (fr["x"], fr["y"], fr["w"], fr["h"]), zhtxt,
                ImageFont.truetype(FONT_PATH, 36), col, (18, 10, 4, 255), 3, 36
            )
    if_img.save(os.path.join(ZH_DIR, "InterfaceTexture2x.png"))
    print("Built zh/InterfaceTexture2x.png")


def main():
    os.makedirs(ZH_DIR, exist_ok=True)
    chars = build_strings_file()
    build_zh_bmfont(chars)
    build_localized_atlases()
    print("Localization build complete ->", OUT_DIR)


if __name__ == "__main__":
    main()
