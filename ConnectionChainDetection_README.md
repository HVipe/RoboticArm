# 连接链检测功能使用说明

## 📋 功能概述

**连接链检测** (Connection Chain Detection) 允许物体通过同类物体**间接接触**正确容器时，也被计入正确分类。

---

## 🎯 功能效果

### **传统检测（禁用连接链）：**
```
物体 A 直接接触容器 → ✅ 正确分类
物体 A 没有接触容器 → ❌ 不计数
```

### **连接链检测（启用）：**
```
场景1：直接接触
物体 A → 容器
✅ 正确分类

场景2：通过一个物体间接接触
物体 A → 物体 B → 容器
(A 和 B 都是同类，如 CubeWhite)
✅ 正确分类

场景3：通过多个物体间接接触
物体 A → 物体 B → 物体 C → 物体 D → 容器
(A, B, C, D 都是 CubeWhite)
✅ 正确分类

场景4：孤立岛屿
物体 A → 物体 B → 物体 C
(没有接触到容器)
❌ 不计数
```

---

## ⚙️ Inspector 设置

在 `ObjectSorter` 组件中：

### **连接链检测设置：**
- **Enable Connection Chain Detection** = ✅ 勾选
  - 启用连接链检测功能
  
- **Connection Detection Radius** = `0.6`
  - 检测物体之间接触的范围（半径）
  - 根据物体大小调整
  
- **Max Recursion Depth** = `20`
  - 最大递归深度，防止性能问题
  - 物体链条超过此深度会停止检测

---

## 🎮 使用方法

### **方法1：自动检测（推荐）**

在你的碰撞检测逻辑中调用：

```csharp
void OnCollisionEnter(Collision collision)
{
    GameObject obj = collision.gameObject;
    
    // 使用连接链检测
    if (objectSorter.IsConnectedToCorrectContainer(obj))
    {
        // 物体连接到正确容器（直接或间接）
        objectSorter.ManuallyAddCorrectSort();
        Debug.Log($"{obj.name} 已连接到正确容器！");
    }
    else
    {
        // 物体未连接到正确容器
        Debug.Log($"{obj.name} 未连接到正确容器");
    }
}
```

---

### **方法2：手动测试**

1. 运行游戏
2. 在 **Hierarchy** 中选中要测试的物体
3. 在 **ObjectSorter** 组件上右键
4. 选择 **"测试连接链检测（选中物体）"**
5. 查看 **Console** 输出的详细检测过程

---

## 📊 调试信息

启用 `Show Debug Info` 后，Console 会显示详细的检测过程：

```
[ObjectSorter] 🔍 [深度0] 检查物体: CubeWhite_A (标签: CubeWhite)
[ObjectSorter] 🔗 CubeWhite_A 接触到 2 个同类物体
[ObjectSorter]   🔍 [深度1] 检查物体: CubeWhite_B (标签: CubeWhite)
[ObjectSorter]   🔗 CubeWhite_B 接触到 1 个同类物体
[ObjectSorter]     🔍 [深度2] 检查物体: CubeWhite_C (标签: CubeWhite)
[ObjectSorter]     💚 CubeWhite_C 直接接触正确容器: WhiteContainer (tag: WhiteContainer)
[ObjectSorter]     ✅ CubeWhite_C 直接接触正确容器！
[ObjectSorter]   ✅ CubeWhite_B 通过 CubeWhite_C 间接接触正确容器！
[ObjectSorter] ✅ CubeWhite_A 通过 CubeWhite_B 间接接触正确容器！
[ObjectSorter] 🔗 连接链检测结果: CubeWhite_A → ✅ 已连接
```

---

## ⚙️ 参数调整建议

### **Connection Detection Radius：**
- **物体小**（0.5 单位）：`0.3 - 0.5`
- **物体中等**（1.0 单位）：`0.6 - 0.8`
- **物体大**（2.0 单位）：`1.0 - 1.5`

### **Max Recursion Depth：**
- **简单堆叠**（2-3 层）：`5 - 10`
- **中等堆叠**（5-10 层）：`15 - 20`
- **复杂堆叠**（>10 层）：`30 - 50`

**注意**：深度越大，性能消耗越高！

---

## 🎯 实际应用场景

### **场景1：容器内堆叠物体**
```
容器内有 10 个白色 Cube 堆叠成塔
只有底部的 2-3 个 Cube 直接接触容器
启用连接链检测后：
    → 所有 10 个 Cube 都算正确分类 ✅
```

### **场景2：物体散落在容器边缘**
```
一些 Cube 散落在容器边缘，彼此接触
但只有部分 Cube 接触容器
启用连接链检测后：
    → 所有相连的 Cube 都算正确分类 ✅
```

### **场景3：桥接结构**
```
Cube A - Cube B - Cube C - 容器
Cube A 距离容器较远，但通过 B 和 C 连接
启用连接链检测后：
    → Cube A 也算正确分类 ✅
```

---

## ⚠️ 性能注意事项

### **优点：**
- ✅ 更智能的分类判断
- ✅ 适合堆叠场景
- ✅ 防止误判

### **缺点：**
- ⚠️ 递归检测会消耗性能
- ⚠️ 物体数量多时可能卡顿

### **优化建议：**
1. **限制递归深度**：设置合理的 `Max Recursion Depth`
2. **减小检测范围**：降低 `Connection Detection Radius`
3. **按需启用**：只在需要的场景启用
4. **缓存结果**：对已检测的物体缓存结果（可自行实现）

---

## 🎓 算法原理

使用 **深度优先搜索 (DFS)** 算法：

```
从物体 A 开始
    ↓
1. 检查 A 是否直接接触容器
   - 是 → 返回 true
   - 否 → 继续
    ↓
2. 查找所有与 A 接触的同类物体
    ↓
3. 对每个同类物体递归执行步骤 1-2
    ↓
4. 如果任何一条路径找到容器 → 返回 true
   否则 → 返回 false
```

**防止死循环**：
- 使用 `HashSet<GameObject>` 记录已访问的物体
- 限制最大递归深度

---

## 🐛 常见问题

### **Q: 物体明明接触了容器，为什么检测不到？**
**A**: 增大 `Connection Detection Radius`

### **Q: 检测很慢，卡顿？**
**A**: 减小 `Max Recursion Depth` 或 `Connection Detection Radius`

### **Q: 物体通过非同类物体接触容器，能算吗？**
**A**: 不能。连接链只检测**同类物体**（相同 tag）

### **Q: 可以禁用吗？**
**A**: 可以！取消勾选 `Enable Connection Chain Detection`

---

## 📝 代码示例

### **示例1：检查单个物体**
```csharp
GameObject cube = GameObject.Find("CubeWhite_1");
bool connected = objectSorter.IsConnectedToCorrectContainer(cube);

if (connected)
{
    Debug.Log("✅ 物体已连接到正确容器");
}
```

### **示例2：批量检查**
```csharp
GameObject[] cubes = GameObject.FindGameObjectsWithTag("CubeWhite");

foreach (GameObject cube in cubes)
{
    if (objectSorter.IsConnectedToCorrectContainer(cube))
    {
        Debug.Log($"✅ {cube.name} 已连接");
    }
    else
    {
        Debug.Log($"❌ {cube.name} 未连接");
    }
}
```

---

## 🎉 总结

连接链检测功能让分类系统更加智能和宽容，适合：
- 堆叠场景
- 复杂布局
- 需要容错的分类系统

根据你的场景需求，灵活调整参数即可！





