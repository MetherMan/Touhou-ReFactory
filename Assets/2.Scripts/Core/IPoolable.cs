/// <summary>
/// 풀에서 대여되거나 반환되는 시점에 명시적인 상태 복원이 필요한 컴포넌트가 구현합니다.
/// Unity의 OnEnable/OnDisable과 달리 최초 Instantiate 뒤에도 PooledInstance가 준비된 상태에서 호출됩니다.
/// </summary>
public interface IPoolable
{
    void OnSpawnedFromPool();
    void OnReturnedToPool();
}
