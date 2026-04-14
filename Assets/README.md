# HuaDiBei-Unity
最好在vscode或者vs2022里查看，或者点击编辑查看，树状图显示有问题
####介绍  
本仓库用于将Unity文件导入到华迪杯项目中。注意：除了可以像在GitHub上那样使用git/cmd终端命令进行提交外，你还可以直接点击右上角的加号，选择文件或文件夹进行提交，支持拖拽操作，但提交时需要为扩展内容添加一个新的提交记录。 
然后在提交时记得完整详细的写好此次改动的内容，记得加上前缀，比如fix:修复xxxxbug，常用的前缀有：  
1. feat:	新增功能（feature）	feat: 新增用户登录模块  
2. fix:	修复 bug	fix: 解决订单支付失败问题  
3. docs:	文档修改（仅文档）	docs: 更新API接口说明  
4. style:	代码格式调整（不影响逻辑）	style: 统一代码缩进  
5. refactor:	代码重构（不增功能 / 修 bug）	refactor: 优化订单处理逻辑  
6. test:	新增 / 修改测试代码	test: 补充用户模块单元测试  
7. chore:	构建 / 工具 / 依赖等配置修改	chore: 升级npm依赖包  
8. perf:	性能优化	perf: 优化列表渲染速度  
9. revert:	回滚之前的提交	revert: 撤销feat: 新增登录模块   

除插件外所有的脚本根据用途存放在Script对应子文件夹下！！ 

接下来是文件的详情(在每次提交完成后记得在对应的地方补充，记得在每次换行前加两个空格！！)     
####Animations:    
 1.YuAnimation:御马游戏（YuScene）中马的动画  
####Font:该文件夹是关于各种中文字体的   
####Materials:测试用（后续待定）  
####Models:  
 ###RenderTexture:  
   1.MusicScene:渲染贴图   
 ###YuScene:整个文件夹包括御马游戏中马、跑酷场景、障碍物的模型、贴图、预制体   
 ###材质贴图:   
  ##UI:  
   1-5:左右箭头image,按钮image,文本框ui素材   
####Prefabs:  
 ###YuScene:  
  ##OtherPanel:  
  1-6:各种ui的预制体（开始、暂停、结束、成功等）  
  ##StudyPanel:  
  1-2:游戏开始时的学习介绍面板预制体  
####Scenes:
 ###TestScene:测试场景,目前的交互脚本都没有问题,这几天用timeline导演一下剧情流程  
 ###YuScene:御马游戏,玩法功能全部实现,后续可以继续优化,时间充足的话可以添加玩法  
####TextMeshPro:TMP插件库,没什么好说的  
脚本架构  
Scripts/  
├── MainScene/                          # 主场景  
│   ├── NPC/  
│   │   ├── NPCInteraction.cs           # NPC交互（触发、对话、小游戏跳转） 
│   │   └── ShowNPCTMP.cs              # NPC头顶名称显示  
│   │
│   ├── Dialogue/
│   │   └── DialoguesModern.cs         # 对话UI（有打字机效果和立绘）  
│   │
│   ├── Player/  
│   │   ├── PlayerControl.cs           # 玩家移动控制  
│   │   └── CameraController.cs        # 摄像机跟随控制  
│   │
│   └── GameLogicManager/  
│       ├── OptimizedSceneManager.cs   # 场景管理（子场景加载/卸载）  
│       └── GameStateManager.cs        # 状态管理（会话保存/恢复）  
│
├── Reusable/                           # 可复用组件  
│   └── RollingUI/
│       └── RollingUI.cs               # 3D旋转轮播选择UI  
│
└── LiuYi/                             # 小游戏1  
    └── YuScene/
        ├── BasicYuLogic/  
        │   ├── Player/  
        │   │   ├── Player.cs           #玩家状态  
        │   │   ├── move_control.cs     #移动控制  
        │   │   └── Ui3DCamera.cs       #3D UI摄影机  
        │   ├── Scene/  
        │   │   └── ExitManager.cs      #退出管理  
        │   └── SuccessJudge/  
        │       └── YuWin.cs            #胜利判定  
        ├── StudyPanelLogic/  
        │   ├── UI_Control.cs           #学习（介绍）界面控制  
        │   ├── ShowText.cs             #文本显示（旧版Text用的） 
        │   └── fanye_ui.cs             #翻页  
        └── OtherPanelLogic/  
            ├── canvas_control.cs       #canvas控制   
            └── gameback.cs             #返回菜单（后续可能有用，待删除）  

一、NPC交互流程  
玩家点击 NPC (OnTriggerEnter)  
        ↓  
NPCInteraction.Interact()  
        ↓  
1. 禁用玩家控制 (PlayerControl.iscanplay = false)  
2. 保存原始摄像机位置  
3. 移动摄像机到 NPC 面前  
4. 显示对话面板 (dialoguesModern.gameObject.SetActive(true))  
5. 加载对话内容 (DialoguesModern.LoadDialogues())  
    ↓   
玩家操作  
    ├── 点击"下一句"按钮 → DialoguesModern.NextLine()  
    ├── 点击"关闭"按钮 → NPCInteraction.EndInteraction()  
    └── 点击"小游戏"按钮 → NPCInteraction.OnMiniGameButtonClick()  

二、对话结束流程   
DialoguesModern.NextLine() (对话结束)  
    ↓  
DialoguesModern.ManualClose()  
    ↓  
NPCInteraction.EndInteraction()  
    ↓  
1. 隐藏对话面板  
2. 移动摄像机回原始位置   
3. 启用 CameraController   
4. 恢复玩家控制 (PlayerControl.iscanplay = true)  
5. 恢复鼠标锁定  

三、小游戏跳转流程（是场景叠加方式，更适合这个项目，用堆栈方式卸载子场景、主场景不变）  
NPCInteraction.OnMiniGameButtonClick()  
    ↓  
1. 隐藏对话面板  
2. 保存 NPC 会话 (NPCGameStateManager.SaveNPCSession)  
3. OptimizedSceneManager.LoadSubScene("MiniGameScene")  
    ↓  
子场景加载  
    ↓  
返回主场景，子场景卸载    
    ↓  
NPCGameStateManager.RestoreNPCSession()  
    ↓  
恢复玩家位置和摄像机状态  


四、场景管理流程  
OptimizedSceneManager.LoadSubScene(sceneName)  
    ↓  
1. 保存主场景玩家状态  
2. 保存光照设置  
3. 卸载当前子场景（如果有）  
4. 加载新子场景 (Additive 模式)  
5. 禁用主场景摄像机  
    ↓  
子场景运行时  
    ↓  
OptimizedSceneManager.ReturnToMainScene()  
    ↓  
1. 卸载子场景  
2. 恢复主场景光照  
3. 启用主场景摄像机  
4. 恢复玩家位置和控制  

五、事件订阅关系  
OptimizedSceneManager  
    ├── OnSceneLoaded → NPCInteraction.OnSceneLoaded  
    ├── OnSceneUnloaded → NPCInteraction.OnSceneUnloaded  
    ├── OnReturnedToMain → NPCInteraction.OnReturnedToMain  
    │  
    └── NPCGameStateManager  
          ├── OnSceneLoaded → OnSceneLoaded  
          ├── OnSceneUnloaded → OnSceneUnloaded  
          └── OnReturnedToMain → OnReturnedToMain  
  
DialoguesModern  
    ├── OptimizedSceneManager.OnSceneLoaded  
    └── OptimizedSceneManager.OnReturnedToMain  
