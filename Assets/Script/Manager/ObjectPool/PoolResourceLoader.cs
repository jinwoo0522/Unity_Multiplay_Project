using System.Collections.Generic;
using UnityEngine;

// 풀 대상 프리팹의 리소스 로드 전담 — ObjectPoolManager가 소유하고 실행한다.
// 컨테이너는 참조로 넘겨받아 채운다(ref 불필요: 재할당이 아니라 Add만 하므로).
public class PoolResourceLoader
{
    // 네트워크 프리팹 로드 — enum 순서와 로드 순서를 일치시킨다
    public void LoadNetworkPrefabs(List<GameObject> prefabs)
    {
        //0
        GameObject skill = Resources.Load<GameObject>("Prefabs/Skill/ElectricSkill");
        if (skill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("ElectricSkill 스킬 NULL");
            return;
        }
        prefabs.Add(skill);

        GameObject iceExplosion = Resources.Load<GameObject>("Prefabs/Skill/Ice_Explosion");
        if (skill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Ice_Explosion 스킬 NULL");
            return;
        }
        prefabs.Add(iceExplosion);

        GameObject Storm = Resources.Load<GameObject>("Prefabs/Skill/Storm");
        if (skill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Storm 스킬 NULL");
            return;
        }
        prefabs.Add(Storm);

        GameObject Fire_Explosion = Resources.Load<GameObject>("Prefabs/Skill/Fire_Explosion");
        if (skill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Fire_Explosion 스킬 NULL");
            return;
        }
        prefabs.Add(Fire_Explosion);

        GameObject Fire_Buff = Resources.Load<GameObject>("Prefabs/Skill/Fire_Buff");
        if (skill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Fire_Buff 스킬 NULL");
            return;
        }
        prefabs.Add(Fire_Buff);

        GameObject elfMouseSkill = Resources.Load<GameObject>("Prefabs/Skill/Elf_Mouse_Skill");
        if (elfMouseSkill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Elf_Mouse_Skill 스킬 NULL");
            return;
        }
        prefabs.Add(elfMouseSkill);

        GameObject elfQSkill = Resources.Load<GameObject>("Prefabs/Skill/Elf_Q_Skill");
        if (elfQSkill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Elf_Q_Skill 스킬 NULL");
            return;
        }
        prefabs.Add(elfQSkill);

        GameObject goblin = Resources.Load<GameObject>("Prefabs/Monster/Goblin");
        if (goblin == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Goblin 몬스터 NULL");
            return;
        }
        prefabs.Add(goblin);

        GameObject nunQSkill = Resources.Load<GameObject>("Prefabs/Skill/Nun_Q_Skill");
        if (nunQSkill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Q_Skill 스킬 NULL");
            return;
        }
        prefabs.Add(nunQSkill);
    }

    // 로컬(이펙트) 프리팹 로드 — enum 순서와 로드 순서를 일치시킨다
    public void LoadLocalPrefabs(List<GameObject> prefabs)
    {
        //0
        GameObject electricHit = Resources.Load<GameObject>("Prefabs/Effect/Magician/Electronic/ElectronicHitEffect");
        if (electricHit == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("ElectricHit 이펙트 NULL");
            return;
        }
        prefabs.Add(electricHit);

        //1
        GameObject electricPJ= Resources.Load<GameObject>("Prefabs/Effect/Magician/Electronic/ElectronicProjectileEffect");
        if (electricPJ == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("ElectronicProjectileEffect 이펙트 NULL");
            return;
        }
        prefabs.Add(electricPJ);

        //2
        GameObject iceExplosion= Resources.Load<GameObject>("Prefabs/Effect/Magician/IceExplosion/IceExplosionEffect");
        if (iceExplosion == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("iceExplosion 이펙트 NULL");
            return;
        }
        prefabs.Add(iceExplosion);

        
        //3
        GameObject Storm_Effect = Resources.Load<GameObject>("Prefabs/Effect/Magician/Storm/Storm");
        if (Storm_Effect == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Storm_Effect 이펙트 NULL");
            return;
        }
        prefabs.Add(Storm_Effect);

        //4
        GameObject Fire_Explosion_Effect = Resources.Load<GameObject>("Prefabs/Effect/Golem/Fire_Explosion");
        if (Fire_Explosion_Effect == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Fire_Explosion 이펙트 NULL");
            return;
        }
        prefabs.Add(Fire_Explosion_Effect);

        GameObject Fire_Buff_Effect = Resources.Load<GameObject>("Prefabs/Effect/Golem/Fire_Buff");
        if (Fire_Buff_Effect == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Fire_Explosion 이펙트 NULL");
            return;
        }
        prefabs.Add(Fire_Buff_Effect);

        GameObject Motion_Trail_Object = Resources.Load<GameObject>("Prefabs/MotionTrailObject/MotionTrailObject");
        if (Motion_Trail_Object == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Motion_Trail_Object 이펙트 NULL");
            return;
        }
        prefabs.Add(Motion_Trail_Object);

        GameObject FrozenSmoke = Resources.Load<GameObject>("Prefabs/Effect/FrozenSmoke");
        if (FrozenSmoke == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("FrozenSmoke 이펙트 NULL");
            return;
        }
        prefabs.Add(FrozenSmoke);

        GameObject Hit_stone = Resources.Load<GameObject>("Prefabs/Effect/Goblin/Hit_stone");
        if (Hit_stone == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Hit_stone 이펙트 NULL");
            return;
        }
        prefabs.Add(Hit_stone);

        GameObject elfMouseSkill = Resources.Load<GameObject>("Prefabs/Effect/Elf/Elf_Mouse_Skill_Effect");
        if (elfMouseSkill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Elf_Mouse_Skill_Effect 이펙트 NULL");
            return;
        }
        prefabs.Add(elfMouseSkill);

        GameObject elfQSkill = Resources.Load<GameObject>("Prefabs/Effect/Elf/Elf_Q_Skill_Effect");
        if (elfQSkill == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Elf_Q_Skill_Effect 이펙트 NULL");
            return;
        }
        prefabs.Add(elfQSkill);

        GameObject combatText = Resources.Load<GameObject>("Prefabs/UI/CombatText");
        if (combatText == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("CombatText 프리팹 NULL");
            return;
        }
        prefabs.Add(combatText);

        GameObject healEffect = Resources.Load<GameObject>("Prefabs/Effect/Heal_Effect");
        if (healEffect == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Heal_Effect 프리팹 NULL");
            return;
        }
        prefabs.Add(healEffect);

        GameObject nunSlash = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Slash");
        if (nunSlash == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Slash 이펙트 NULL");
            return;
        }
        prefabs.Add(nunSlash);

        GameObject nunDash = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Dash");
        if (nunDash == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Dash 이펙트 NULL");
            return;
        }
        prefabs.Add(nunDash);

        GameObject nunHit = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Hit");
        if (nunHit == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Hit 이펙트 NULL");
            return;
        }
        prefabs.Add(nunHit);

        GameObject nunPierce = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Pierce");
        if (nunPierce == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Pierce 이펙트 NULL");
            return;
        }
        prefabs.Add(nunPierce);

        GameObject nunFlare = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Flare");
        if (nunFlare == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Flare 이펙트 NULL");
            return;
        }
        prefabs.Add(nunFlare);

        GameObject nunProjectile = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Projectile");
        if (nunProjectile == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Projectile 이펙트 NULL");
            return;
        }
        prefabs.Add(nunProjectile);

        GameObject nunProjectileHit = Resources.Load<GameObject>("Prefabs/Effect/Nun/Nun_Projectile_Hit");
        if (nunProjectileHit == null)
        {
            GameManager.Instance.DebugMessage<PoolResourceLoader>("Nun_Projectile_Hit 이펙트 NULL");
            return;
        }
        prefabs.Add(nunProjectileHit);
    }
}
