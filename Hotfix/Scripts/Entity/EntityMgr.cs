using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EntityMgr : Singleton<EntityMgr>
{
    private Dictionary<int, GameEntityData> _EntityDataMap = new();

    public GameEntityData GetEntityData(in int entityID)
    {
        if (!_EntityDataMap.TryGetValue(entityID, out var entityData))
            return null;
        return entityData;
    }
    public T GetEntityData<T>(in int entityID)
    {
        var entityData = GetEntityData(entityID);
        if (entityData is not T tData)
            return default;
        return tData;
    }
    public bool IsValid(in int entityID)
    {
        var result = _EntityDataMap.ContainsKey(entityID);
        return result;
    }

    public int CreateEntityData(in int typeId)
    {
        var userData = ClassPoolMgr.Instance.Pull<GameEntityUserData>();
        var entityId = CreateEntityData(in typeId, userData);
        ClassPoolMgr.Instance.Push(userData);
        return entityId;
    }

    public int CreateEntityData(in int typeId, in GameEntityUserData userData)
    {
        var entityId = ABBUtil.GetTempKey();
        userData.entityId = entityId;
        var entityData = TypeDefine.CreateInstance<GameEntityData>(typeId, userData);
        entityData.SetLoadStatus(EnLoadStatus.Start);
        entityData.OnEnable();
        _EntityDataMap.Add(entityId, entityData);
        return entityId;
    }

    public int CreateEntityData<T>(in GameEntityUserData userData)
        where T : GameEntityData, new()
    {
        var entityId = ABBUtil.GetTempKey();
        userData.entityId = entityId;
        var entityData = ClassPoolMgr.Instance.Pull<T>(userData);
        entityData.SetLoadStatus(EnLoadStatus.Start);
        entityData.OnEnable();
        _EntityDataMap.Add(entityId, entityData);
        return entityId;
    }

    public int CreateEntityData<T>()
        where T : GameEntityData, new()
    {
        var userData = ClassPoolMgr.Instance.Pull<GameEntityUserData>();
        var entityID = CreateEntityData<T>(userData);
        ClassPoolMgr.Instance.Push(userData);
        return entityID;
    }
    public void RecycleEntityData(in int entityID)
    {
        if (!_EntityDataMap.TryGetValue(entityID, out var entityData))
            return;
        if (entityData.IsLoadSuccess)
            UnloadEntity(entityID);
        _EntityDataMap.Remove(entityID);
        if (entityData.GetActive())
            entityData.OnDisable();
        entityData.Destroy();
        ClassPoolMgr.Instance.Push(entityData);
    }
    public async void LoadEntity(int entityID)
    {
        var entityData = GetEntityData(entityID);
        if (entityData.LoadStatus != EnLoadStatus.Start)
            return;
        entityData.SetLoadStatus(EnLoadStatus.Loading);
        var loadKey = ABBUtil.GetTempKey();
        entityData.SetLoadKey(loadKey);
        var (isCancel, goID) = await ABBGOMgr.Instance.CreateGOAsync(entityData.LoadTarget, entityData.GetParent())
            .SuppressCancellationThrow();
        if (isCancel)
        {
            entityData.SetLoadStatus(EnLoadStatus.Failed);
            return;
        }
        if (goID < 0)
        {
            entityData.SetLoadStatus(EnLoadStatus.Failed);
            AotDebug.LogError($"加载失败 target: {entityData.LoadTarget}, loadId: {entityID}");
            return;
        }
        if (loadKey != entityData.LoadKey)
        {
            ABBGOMgr.Instance.DestroyGO(goID);
            return;
        }
        entityData.SetLoadStatus(EnLoadStatus.Success);
        entityData.SetGOID(goID);
        entityData.SetIsLoadSuccess(true);
        var go = ABBGOMgr.Instance.GetGo(goID);
        if (!go.TryGetComponent<GameEntity>(out var goEntity))
            throw new System.Exception($"gameobject no exist component : {typeof(GameEntity)}");
        goEntity.SetEntityID(entityID);
        goEntity.LoadCompletion();
        entityData.OnGOCreate(goEntity);

#if UNITY_EDITOR
        go.name = $"{go.name}_{entityID}";
#endif
    }
    public void UnloadEntity(int entityID)
    {
        var entityData = GetEntityData(entityID);
        if (entityData.IsLoadSuccess)
        {
            entityData.EntityGO.OnUnload();
            entityData.OnGODestroy();
            ABBGOMgr.Instance.DestroyGO(entityData.GoId);
            entityData.SetGOID(-1);
            entityData.SetIsLoadSuccess(false);
        }
        entityData.SetLoadStatus(EnLoadStatus.Start);
        entityData.SetLoadKey(-1);
    }
    public int EntityID2RoleID(int m_EntityID)
    {
        return 1;
    }
    public void OnDisableEntity(int entityID)
    {
        var entityData = GetEntityData(entityID);
        if (!entityData.GetActive())
            return;
        entityData.OnDisable();
    }
    public void OnEnableEntity(int entityID)
    {
        var entityData = GetEntityData(entityID);
        if (entityData.GetActive())
            return;
        entityData.OnEnable();
    }

    public bool IsLoadSuccess(in int m_EntityID)
    {
        var entityData = GetEntityData(m_EntityID);
        if (entityData.LoadStatus == EnLoadStatus.Success)
            return true;
        return false;
    }


    #region Other

    public Vector3 GetEntityForword(in int entityId)
    {
        var entityData = GetEntityData(in entityId);
        var forword = entityData.Forword;
        return forword;
    }

    public void SetEntityWorldPos(in int sceneEntityId, in Vector3 worldPos)
    {
        var entityData = GetEntityData(in sceneEntityId);
        entityData.SetPosition(in worldPos);
    }
    public ref readonly Vector3 GetEntityRotation(in int entityId)
    {
        var entityData = GetEntityData(in entityId);
        ref readonly var rotation = ref entityData.GetLocalRotation();
        return ref rotation;
    }
    public ref readonly Vector3 GetEntityScale(in int entityId)
    {
        var entityData = GetEntityData(in entityId);
        ref readonly var scale = ref entityData.GetLocalScale();
        return ref scale;
    }
    public void SetEntityScale(in int entityId, in float scale)
    {
        SetEntityScale(entityId, Vector3.one * scale);
    }
    public void SetEntityScale(in int entityId, in Vector3 scale)
    {
        var entityData = GetEntityData(in entityId);
        entityData.SetLocalScale(scale);
    }
    public void SetEntityRotation(in int sceneEntityId, in Vector3 rotation)
    {
        var entityData = GetEntityData(in sceneEntityId);
        entityData.SetLocalRotation(in rotation);
    }
    public Vector3 GetEntityRotationOffset(in int entityId, in Vector3 rotOffset)
    {
        ref readonly var rotation = ref GetEntityRotation(in entityId);
        var result = rotation + rotOffset;
        return result;
    }
    public Vector3 GetEntityScaleOffset(in int entityId, in Vector3 scaleOffset)
    {
        ref readonly var rotation = ref GetEntityScale(in entityId);
        var result = rotation + new Vector3(scaleOffset.x * rotation.x, scaleOffset.y * rotation.y, scaleOffset.z * rotation.z);
        return result;
    }
    public Vector3 GetEntityWorldPosOffset(in int entityId, in Vector3 dirOffset)
    {
        ref readonly var worldPos = ref GetEntityWorldPos(in entityId);
        var entityData = GetEntityData(in entityId);
        var result = worldPos
            + entityData.Forword * dirOffset.z
            + entityData.Up * dirOffset.y
            + entityData.Right * dirOffset.x;
        return result;
    }
    public ref readonly Vector3 GetEntityWorldPos(in int entityId)
    {
        var entityData = GetEntityData(in entityId);
        ref readonly var worldPos = ref entityData.GetWorldPos();
        return ref worldPos;
    }
    public Vector2 GetEntityWorldPos2D(in int entityId)
    {
        ref readonly var worldPos = ref GetEntityWorldPos(in entityId);
        return (Vector2)worldPos;
    }
    public T GetEntityComponent<T>(in int entityId)
    {
        var entityData = GetEntityData(in entityId);
        var com = entityData.GetEntityComponent<T>();
        return com;
    }
    public bool GetEntityIsLoadSuccess(in int entityID)
    {
        var entityData = GetEntityData(in entityID);
        return entityData.IsLoadSuccess;
    }

    #endregion
}

