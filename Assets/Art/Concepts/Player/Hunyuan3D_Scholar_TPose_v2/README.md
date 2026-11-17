# 书生主角 T Pose 四视图 v2

正式交付：清秀古风男性书生、较大的杏眼、浅青长袍、布质束腰、文人发髻与横穿木簪。按用户修正将袍摆加长至脚踝附近，基本遮住裤腿，主要露出鞋面；保留 T Pose。旧版 Hunyuan3D_TPose_v1 保留，本次没有覆盖旧图。

| 文件 | 视角 |
| --- | --- |
| Player_Scholar_TPose_Front.png | 正面，主参考 |
| Player_Scholar_TPose_Back.png | 背面 |
| Player_Scholar_TPose_Left.png | 角色自身左侧，鼻尖朝画面左 |
| Player_Scholar_TPose_Right.png | 角色自身右侧，鼻尖朝画面右 |

四张均为独立 PNG。侧面手臂保持 T Pose，只是在侧视相机中朝向或背离镜头，因此投影缩短。

建议在混元 3D 中将正面作为主图，其余图片放入匹配的背面和左右侧面槽位；以界面的实际视角定义核对。

建议描述：严格保持参考人物的五官与较大眼睛、发髻和横穿发簪、浅青交领及踝长袍、深青布腰带及布鞋。长袍遮住裤腿，不改回短袍，不添加帽子、头巾、武器、毛笔或其他配饰，保持双臂水平伸直的全身 T Pose。

由内置 imagegen 编辑生成，完整提示词见 generation-prompts.json。背面及侧面使用本版正面为唯一人物设计参考。AI 多视图局部衣褶及缝线可能有细微差异，不是同一真实网格渲染的精密正投影。

已视觉检查：长袍长度、发簪、人物总体一致性和 T Pose 投影。未验证：混元 3D 实际重建、拓扑和骨骼蒙皮；长袍下摆需在模型生成后检查权重和走跑变形。

管理员枚举与逐项复制核验记录：C:/Users/20586/AppData/Local/Codex/PlayerScholarLongRobe-20261116。原始生成图保留在 Codex generated_images 中，本次未创建项目临时工具。
