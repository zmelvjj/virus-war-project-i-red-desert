using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SkillTreeManager : MonoBehaviour
{
    public static SkillTreeManager Instance { get; private set; }
    public static bool HasInstance => Instance != null;

    readonly Dictionary<string, SkillNodeData> m_NodeData = new();
    readonly Dictionary<string, HashSet<string>> m_ParentGuids = new();
    readonly Dictionary<string, SkillNodeState> m_NodeStates = new();
    readonly HashSet<string> m_UnlockedNodeGuids = new();
    readonly HashSet<string> m_RevealedPrerequisites = new();
    readonly Stack<string> m_PrerequisitesToVisit = new();

    SkillTreeData m_TreeData;
    SkillTreeUI m_TreeUi;
    DNAWallet m_Wallet;
    bool m_Initialized;

    public event Action<SkillNodeData> OnNodeUnlocked;
    public event Action Initialized;
    public event Action PresentationChanged;

    public SkillTreeData TreeData => m_TreeData;
    public IReadOnlyDictionary<string, SkillNodeState> NodeStates => m_NodeStates;
    public IReadOnlyCollection<string> UnlockedNodeGuids => m_UnlockedNodeGuids;
    public bool IsInitialized => m_Initialized;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        SkillTreeNodeUI.NodePointerUp += HandleNodePointerUp;
        AttachWallet();
    }

    void OnDisable()
    {
        SkillTreeNodeUI.NodePointerUp -= HandleNodePointerUp;
        if (m_Wallet != null)
            m_Wallet.OnDNAChanged -= HandleDnaChanged;

        m_Wallet = null;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Initialize(
        SkillTreeData treeData,
        SkillTreeUI treeUi,
        IReadOnlyDictionary<string, SkillNodeData> nodeData)
    {
        m_Initialized = false;
        m_TreeData = treeData;
        m_TreeUi = treeUi;
        m_NodeData.Clear();
        m_ParentGuids.Clear();
        m_NodeStates.Clear();
        m_UnlockedNodeGuids.Clear();

        foreach (var pair in nodeData)
        {
            m_NodeData.Add(pair.Key, pair.Value);
            m_ParentGuids.Add(pair.Key, new HashSet<string>());
        }

        foreach (var connection in treeData.Connections)
        {
            if (!m_NodeData.ContainsKey(connection.ParentNodeGuid)
                || !m_NodeData.ContainsKey(connection.ChildNodeGuid))
            {
                Debug.LogError(
                    $"[SkillTreeManager] 연결 대상 Node GUID가 없습니다: "
                    + $"{connection.ParentNodeGuid} -> {connection.ChildNodeGuid}",
                    treeData);
                return;
            }

            m_ParentGuids[connection.ChildNodeGuid].Add(connection.ParentNodeGuid);
        }

        var rootCount = 0;
        foreach (var parentGuids in m_ParentGuids.Values)
        {
            if (parentGuids.Count == 0)
                rootCount++;
        }

        if (rootCount != 1)
        {
            Debug.LogWarning(
                $"[SkillTreeManager] Parent가 없는 Root Node는 하나여야 합니다. 현재 개수: {rootCount}",
                treeData);
        }

        m_Initialized = true;
        AttachWallet();
        RecalculateStates();
        Initialized?.Invoke();
    }

    public SkillNodeState GetState(string nodeGuid)
    {
        return m_NodeStates[nodeGuid];
    }

    public bool TryGetNodeData(string nodeGuid, out SkillNodeData nodeData)
    {
        return m_NodeData.TryGetValue(nodeGuid, out nodeData);
    }

    public bool IsVisible(string nodeGuid)
    {
        return m_NodeStates.TryGetValue(nodeGuid, out var state)
            && (state != SkillNodeState.Locked || m_RevealedPrerequisites.Contains(nodeGuid));
    }

    public bool CanPurchase(string nodeGuid)
    {
        return m_Initialized
            && m_NodeStates.TryGetValue(nodeGuid, out var state)
            && state == SkillNodeState.Open
            && (m_NodeData[nodeGuid].DNACost == 0
                || (DNAWallet.HasInstance && DNAWallet.Instance.CanSpendDNA(m_NodeData[nodeGuid].DNACost)));
    }

    public bool TryUnlock(string nodeGuid)
    {
        if (!CanPurchase(nodeGuid))
            return false;

        var nodeData = m_NodeData[nodeGuid];
        if (nodeData.DNACost > 0 && !DNAWallet.Instance.TrySpendDNA(nodeData.DNACost))
            return false;

        m_UnlockedNodeGuids.Add(nodeGuid);
        RecalculateStates();
        OnNodeUnlocked?.Invoke(nodeData);
        return true;
    }

    public void RestoreUnlockedNodes(IEnumerable<string> nodeGuids)
    {
        if (!m_Initialized)
            return;

        m_UnlockedNodeGuids.Clear();
        var savedGuids = new HashSet<string>(nodeGuids);
        var restoredNodes = new List<SkillNodeData>();
        foreach (var nodeData in m_TreeData.Nodes)
        {
            if (!savedGuids.Contains(nodeData.Guid))
                continue;

            m_UnlockedNodeGuids.Add(nodeData.Guid);
            restoredNodes.Add(nodeData);
        }

        RecalculateStates();
        foreach (var nodeData in restoredNodes)
            OnNodeUnlocked?.Invoke(nodeData);
    }

    void HandleNodePointerUp(string nodeGuid)
    {
        TryUnlock(nodeGuid);
    }

    void RecalculateStates()
    {
        m_NodeStates.Clear();

        foreach (var guid in m_NodeData.Keys)
            m_NodeStates.Add(guid, CalculateState(guid));

        RecalculateRevealedPrerequisites();
        RefreshPresentation();
    }

    internal void RefreshPresentation()
    {
        m_TreeUi.ApplyStates(this);
        RefreshPurchaseAvailability();
    }

    void RefreshPurchaseAvailability()
    {
        m_TreeUi.ApplyPurchaseAvailability(this);
        PresentationChanged?.Invoke();
    }

    void AttachWallet()
    {
        if (m_Wallet != null || !DNAWallet.HasInstance)
            return;

        m_Wallet = DNAWallet.Instance;
        m_Wallet.OnDNAChanged += HandleDnaChanged;
    }

    void HandleDnaChanged(int _)
    {
        if (m_Initialized)
            RefreshPurchaseAvailability();
    }

    void RecalculateRevealedPrerequisites()
    {
        m_RevealedPrerequisites.Clear();
        foreach (var pair in m_NodeStates)
        {
            if (pair.Value == SkillNodeState.Closed && m_RevealedPrerequisites.Add(pair.Key))
                m_PrerequisitesToVisit.Push(pair.Key);
        }

        while (m_PrerequisitesToVisit.TryPop(out var guid))
        {
            foreach (var parentGuid in m_ParentGuids[guid])
            {
                if (m_NodeStates[parentGuid] != SkillNodeState.Unlocked
                    && m_RevealedPrerequisites.Add(parentGuid))
                {
                    m_PrerequisitesToVisit.Push(parentGuid);
                }
            }
        }
    }

    SkillNodeState CalculateState(string nodeGuid)
    {
        if (m_UnlockedNodeGuids.Contains(nodeGuid))
            return SkillNodeState.Unlocked;

        var parentGuids = m_ParentGuids[nodeGuid];
        if (parentGuids.Count == 0)
            return SkillNodeState.Open;

        var unlockedParentCount = 0;
        foreach (var parentGuid in parentGuids)
        {
            if (m_UnlockedNodeGuids.Contains(parentGuid))
                unlockedParentCount++;
        }

        if (unlockedParentCount == 0)
            return SkillNodeState.Locked;

        return unlockedParentCount == parentGuids.Count
            ? SkillNodeState.Open
            : SkillNodeState.Closed;
    }
}
