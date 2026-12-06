# 物品图标放这里

背包里每一行左边那个小方框，会从这个文件夹找图。

规则：**文件名 = 物品 id**，例如

    item_doll_1.png
    item_doll_2.png
    item_06.png

也支持简写（会自动退而求其次去找）：

    doll_1.png          等价于 item_doll_1
    人偶 1.png           等价于背包里显示的名字

做法二选一：

1. 直接把图片拖进这个文件夹，选中图 → Inspector 里 Texture Type 设 Sprite (2D and UI)，Pixels Per Unit 100，点 Apply
2. 选中图片 → 菜单 工具 / 25小时 / 把选中的图片设为物品图标（文件名=物品id），会自动导入好

换图之后，如果界面还是旧图，点菜单 工具 / 25小时 / 清掉物品图标缓存（换图后点这个），或者重开 Play。