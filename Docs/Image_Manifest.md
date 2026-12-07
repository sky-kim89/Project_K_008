# 아이콘 목록 (코드·데이터에서 뽑은 것)

> 자동 생성 — `python Docs/tools/extract_image_manifest.py` 로 다시 만든다. 손으로 고치지 않는다.
> 이름·의미 칸은 **게임 데이터 원문**이다. 그림이 이 뜻과 어긋나면 그림이 틀린 것이다. `N` 은 런타임 숫자 자리다.
> 경로는 전부 `Assets/_project/3.Textures/Icons/SoulMercenaries/<파일>.png` · 지금 전부 48×48 더미.
> '현재' = 지금 더미를 찍은 IconArt 조합(글리프 · 색 · 판/테두리 · 뱃지) — 다시 그릴 때 되풀이하지 말 것.
> 제작 규칙은 `Docs/Image_Production_Brief.md` 가 정본이다 — 이 파일은 목록일 뿐이다.

| 계열 | 장수 |
|---|---:|
| 스탯 | 95 |
| 상태 이상 | 12 |
| 패턴 분류 | 6 |
| 직업 | 8 |
| 패턴 (행동) | 51 |
| 용병 스킬 | 63 |
| 영혼 스킬 | 58 |
| 패시브 (종족·영혼) | 41 |
| 패시브 (용병 고유) | 98 |
| UI 기호 | 45 |
| **합계** | **477** |

## 스탯 (95)

이름·설명 = 스탯 규칙(StatRules)과 `SoulDescribe.LowerDescription` 원문

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `stat_Accuracy` | Eye #F0F0A0 Plate/Cut | 명중 | 공격을 상대가 늦게 알아챕니다. 기본 0.75를 넘는 만큼 상대의 반응이 늦어져 피하기 어렵습니다. |  |
| `stat_ActionSpeed` | Hourglass #C0C0E0 Plate/Cut | 행동 속도 | 공격·이동 패턴의 행동 시간을 나눕니다 (0.5~2배). |  |
| `stat_Agility` | Boot #58B8E8 Radial/Round | 민첩 | 행동 속도, 이동 속도, 명중과 회피를 올립니다. 둔화에 버팁니다. |  |
| `stat_AntiMagic` | Aura #E060D0 Radial/Round | 항마력 | 마법 내성을 올려 마법 피해를 줄입니다. |  |
| `stat_Armor` | Shield #6090E0 Plate/Cut | 방어력 | 물리 피해에서 빼집니다. 관통이 높은 공격에는 덜 막힙니다. |  |
| `stat_ArmorShred` | Shield #F06060 Plate/Cut +Down | 방어 무시 |  |  |
| `stat_Attack` | Sword #F08040 Plate/Cut | 공격력 | 물리 패턴의 기본 피해에 더해집니다. |  |
| `stat_BattleCaster` | Spiral #F0A040 Plate/Cut +Bolt | 전투 시전 |  |  |
| `stat_BleedResist` | Drop #D02020 Plate/Cut +Minus | 출혈 내성 |  |  |
| `stat_BodyWeight` | Scales #C8A070 Plate/Cut | 몸무게 | 넉백 거리와 도약 충격파 발동 조건에 쓰입니다. |  |
| `stat_BookDiscount` | Coin #80C0F0 Plate/Cut +Down | 스킬북 보존 |  |  |
| `stat_BuffDuration` | Banner #F0C040 Plate/Cut +Clock | 강화 지속 |  |  |
| `stat_BurnResist` | Flame #F08020 Plate/Cut +Minus | 화상 내성 |  |  |
| `stat_ChainBonus` | Chain #F0E060 Plate/Cut +Plus | 연쇄 추가 |  |  |
| `stat_ChillResist` | Pulse #70D0F0 Plate/Cut +Minus | 냉기 내성 |  |  |
| `stat_ColdAttack` | Pulse #80D8FF Burst/Cut +Plus | 냉기 공격 |  |  |
| `stat_ColdResist` | Pulse #80D8FF Split/Cut +Minus | 냉기 저항 |  |  |
| `stat_CritChance` | Star #F0D040 Plate/Cut +Percent | 치명타 확률 |  |  |
| `stat_CritDamage` | Star #F06040 Plate/Cut +Plus | 치명타 피해 |  |  |
| `stat_CrowdFury` | Soldiers #F06040 Plate/Cut +Up | 난전의 흥분 |  |  |
| `stat_CursedHp` | Heart #9050B0 Plate/Cut +Minus | 저주 (최대 HP) |  |  |
| `stat_DarkSight` | Eye #80A0FF Plate/Cut +Plus | 어둠 눈 |  |  |
| `stat_DeathDefy` | Heart #F0D040 Plate/Cut +Star | 거부 (층마다 1회) |  |  |
| `stat_DefyRage` | Fist #F04040 Plate/Cut +Star | 불사의 분노 |  |  |
| `stat_DoubleHit` | Sword #F0A0A0 Plate/Cut +Plus | 연격 확률 |  |  |
| `stat_DownResist` | Boot #E8C860 Plate/Cut +Plus | 다운 저항 | 부상 2단계 이상에서 스태미나가 바닥났을 때 맞아도 넘어지지 않을 확률입니다. 넘어져도 그만큼 빨리 일어납니다. 정신력 1당 +1.5% (최대 75%). |  |
| `stat_DuelFocus` | Sword #F0E0A0 Plate/Cut +Star | 결투 집중 |  |  |
| `stat_Durability` | Shield #A0A8B8 Radial/Round | 내구도 | 방어력과 물리 내성, 위협도를 올립니다. |  |
| `stat_EarthAttack` | Anvil #C09050 Burst/Cut +Plus | 대지 공격 |  |  |
| `stat_EarthResist` | Anvil #C09050 Split/Cut +Minus | 대지 저항 |  |  |
| `stat_EliteDamage` | Crown #F08040 Plate/Cut +Up | 엘리트·보스 피해 |  |  |
| `stat_Evasion` | Spiral #90E0C0 Plate/Cut | 회피 | 회피·구르기로 범위를 빠져나가는 속도가 빨라집니다. |  |
| `stat_ExecuteBonus` | Skull #F05050 Plate/Cut +Up | 저체력 적 추가 피해 | HP 35% 미만 적에게 근접 피해가 늘어납니다. |  |
| `stat_FearAura` | Eye #A050E0 Halo/Cut +Down | 공포 오라 |  |  |
| `stat_FearResist` | Eye #A050E0 Plate/Cut +Minus | 공포 내성 |  |  |
| `stat_FireAttack` | Flame #F06020 Burst/Cut +Plus | 화염 공격 |  |  |
| `stat_FireFocus` | Flame #F08020 Plate/Cut +Star | 화염 집중 |  |  |
| `stat_FireResist` | Flame #F06020 Split/Cut +Minus | 화염 저항 |  |  |
| `stat_FreePatternChance` | Bolt #F0E060 Plate/Cut +Percent | 무소모 확률 | 패턴을 쓸 때 이 확률로 스태미나를 쓰지 않습니다. |  |
| `stat_FreeSkillChance` | Spiral #F0E060 Plate/Cut +Percent | 스킬 무소모 확률 |  |  |
| `stat_GoldFind` | Coin #F0C040 Plate/Cut +Up | 금화 획득 |  |  |
| `stat_GuardAura` | Shield #6090E0 Halo/Cut +Up | 수호 오라 |  |  |
| `stat_HolyBane` | Cross #F0E0A0 Plate/Cut +Bolt | 퇴마 |  |  |
| `stat_HpRegen` | Heart #70E090 Plate/Cut +Up | HP 재생 | 초당 HP 회복량입니다. |  |
| `stat_ImpactPower` | Anvil #F09030 Radial/Round | 타격력 | 휘두르기·둔기·충격파 피해와 경직(스턴) 확률을 올립니다. |  |
| `stat_KillMana` | Skull #6090F0 Plate/Cut +Plus | 처치 시 MP |  |  |
| `stat_KillStamina` | Skull #F0C040 Plate/Cut +Bolt | 처치 시 스태미나 |  |  |
| `stat_KnockbackResist` | Anvil #8090A0 Plate/Cut +Down | 넉백 저항 | 밀려나는 거리를 줄입니다. |  |
| `stat_LifeSteal` | Drop #E03050 Burst/Cut +Plus | 흡혈 |  |  |
| `stat_LightningAttack` | Bolt #F0F070 Burst/Cut +Plus | 번개 공격 |  |  |
| `stat_LightningResist` | Bolt #F0F070 Split/Cut +Minus | 번개 저항 |  |  |
| `stat_LoadRatio` | Scales #E0A060 Plate/Cut +Up | 무게 부하 |  |  |
| `stat_LootFind` | Anvil #B0A080 Plate/Cut +Up | 장비 드롭 |  |  |
| `stat_LowHpCostReduce` | Heart #F0C040 Plate/Cut +Down | 위기 시 비용 | HP가 N% 아래일 때 스태미나 비용이 이만큼 줄어듭니다. |  |
| `stat_LowHpDamage` | Heart #F04040 Plate/Cut +Bolt | 위기의 일격 |  |  |
| `stat_Luck` | Coin #F0D040 Radial/Round | 운 | 확률형 스킬과 드문 발동을 보정합니다. |  |
| `stat_Magic` | Spiral #A070F0 Radial/Round | 마력 | 마법 피해와 최대 MP, 마법 효과량을 올립니다. |  |
| `stat_MagicResist` | Aura #D080F0 Plate/Cut +Minus | 마법 내성 | 마법 피해를 비율로 줄입니다. |  |
| `stat_ManaRegenRate` | Drop #80C0FF Plate/Cut +Clock | MP 회복 속도 |  |  |
| `stat_ManaShield` | Shield #6080F0 Plate/Cut +Percent | 마나 보호막 |  |  |
| `stat_MaxHp` | Heart #E04848 Plate/Cut | 최대 HP | 0이 되면 쓰러집니다. |  |
| `stat_MaxMp` | Drop #4080F0 Plate/Cut | 최대 MP | 마법 시전과 일부 스킬이 소모합니다. |  |
| `stat_MaxStamina` | Bolt #F0C040 Plate/Cut | 최대 스태미나 | 모든 패턴(공격·방어·이동)이 소모합니다. 부족하면 회복을 기다립니다. HP가 넉넉한데 스태미나가 적으면 회피하지 않고 맞습니다. |  |
| `stat_MoveSpeed` | Boot #80D0F0 Plate/Cut | 이동 속도 | 초당 이동 칸 수입니다. |  |
| `stat_MpRegen` | Drop #60A0FF Plate/Cut +Up | MP 재생 | 초당 MP 회복량입니다. |  |
| `stat_PatternCostReduce` | Gear #90C090 Plate/Cut +Minus | 패턴 비용 | 모든 패턴의 스태미나 비용을 줄입니다 (최대 30%). |  |
| `stat_PetrifyResist` | Chain #A0A0A0 Plate/Cut +Minus | 석화 내성 |  |  |
| `stat_PhysicalResist` | Anvil #B0B0B0 Plate/Cut +Minus | 물리 내성 | 물리 피해를 비율로 줄입니다. |  |
| `stat_PiercePower` | Arrows #D0D050 Radial/Round | 관통력 | 찌르기·활 계열 피해와 방어 관통, 출혈 피해를 올립니다. |  |
| `stat_PoisonResist` | Skull #60D040 Plate/Cut +Minus | 중독 내성 |  |  |
| `stat_PotionPower` | Potion #70E0C0 Plate/Cut +Up | 포션 효과 |  |  |
| `stat_Recovery` | Potion #40D0D0 Radial/Round | 회복력 | MP 회복 속도를 크게, 스태미나 회복 속도를 조금 올립니다. |  |
| `stat_RegenAura` | Cross #70E090 Halo/Cut +Plus | 재생 오라 |  |  |
| `stat_Regeneration` | Cross #70E090 Radial/Round | 재생력 | 초당 HP를 재생합니다. |  |
| `stat_RepeatCostReduce` | Sword #F0C040 Plate/Cut +Down | 연속 사용 비용 | 같은 공격 패턴을 연속으로 쓸 때마다 스태미나 비용이 이만큼 줄어듭니다 (최대 N회 누적). |  |
| `stat_SlashPower` | Sword #F04848 Radial/Round | 절삭력 | 베기·검 계열 피해와 그 공격의 방어 관통을 올립니다. |  |
| `stat_SoulFind` | Aura #B070FF Plate/Cut +Up | 영혼 드롭 |  |  |
| `stat_SpellPower` | Spiral #C090FF Plate/Cut +Up | 마법 위력 | MP를 쓰는 스킬(공격 마법, 저주, 부여, 치유)의 효과에 곱해집니다. 마력 1당 +4%. 지팡이·완드·성구는 그대로, 맨손은 80%, 다른 무기는 50%. |  |
| `stat_SpellReflect` | Star #A0F0F0 Plate/Cut +Percent | 마법 반사 |  |  |
| `stat_StaffBound` | Spiral #A070F0 Plate/Cut +Down | 마법 효과 |  |  |
| `stat_StaminaRegen` | Bolt #F0D060 Plate/Cut +Up | 스태미나 재생 | 초당 회복량입니다. 전투 중에는 N%, 휴식·야영 중에는 N%만큼 회복됩니다. |  |
| `stat_StatusGrade` | Skull #C080F0 Plate/Cut +Up | 상태 이상 강화 |  |  |
| `stat_Strength` | Fist #E0533C Radial/Round | 근력 | 물리 공격력과 밀치기 강도, 무거운 무기의 효율을 올립니다. |  |
| `stat_StunResist` | Star #F0E040 Plate/Cut +Minus | 스턴 내성 |  |  |
| `stat_Thorns` | Shield #C0E060 Plate/Cut +Star | 가시 반사 |  |  |
| `stat_Threat` | Horn #F06060 Plate/Cut | 위협도 | 몬스터는 거리 ÷ 위협도가 가장 작은 용병을 노립니다. 위협·도발로 올릴 수 있습니다. 위협도가 높은 몬스터를 처음 보면 정신력이 모자란 용병은 공포에 빠집니다. |  |
| `stat_TirelessWalk` | Boot #F0C040 Plate/Cut +Up | 지친 걸음 속도 | 스태미나가 바닥났을 때 걷는 속도가 기본 50%에서 이만큼 더해집니다. |  |
| `stat_ToxicAttack` | Drop #80D040 Burst/Cut +Plus | 독 공격 |  |  |
| `stat_ToxicResist` | Drop #80D040 Split/Cut +Minus | 독 저항 |  |  |
| `stat_Vitality` | Heart #58C85A Radial/Round | 체력 | 최대 HP, 최대 스태미나, 스태미나 재생, 신체 상태이상 저항을 올립니다. |  |
| `stat_Will` | Eye #E8C860 Radial/Round | 정신력 | 공포·혼란·스턴·석화에 버티고 그 등급을 낮춥니다. 지쳐 쓰러지는 다운에도 버팁니다. 높을수록 강한 적의 위압감에 겁먹지 않습니다. 동료의 죽음이나 많은 처치를 겪으면 전투 후 성장합니다. |  |
| `stat_WindAttack` | Spiral #A0F0C0 Burst/Cut +Plus | 바람 공격 |  |  |
| `stat_WindResist` | Spiral #A0F0C0 Split/Cut +Minus | 바람 저항 |  |  |
| `stat_WoundMend` | Cross #70E090 Plate/Cut +Plus | 추가 부상 치료 |  |  |
| `stat_WoundResist` | Cross #E06060 Plate/Cut +Minus | 부상 저항 |  |  |

## 상태 이상 (12)

`SoulCombat.StatusName`

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `status_Bleed` | Drop #D02020 Halo/Rivet | 출혈 | 상태 이상 |  |
| `status_Burn` | Flame #F08020 Halo/Rivet | 화상 | 상태 이상 |  |
| `status_Chill` | Pulse #70D0F0 Halo/Rivet | 냉기 | 상태 이상 |  |
| `status_Confuse` | Spiral #E070C0 Halo/Rivet +Star | 혼란 | 상태 이상 |  |
| `status_Fear` | Eye #A050E0 Halo/Rivet | 공포 | 상태 이상 |  |
| `status_Freeze` | Spiral #A0E0FF Halo/Rivet | 빙결 | 상태 이상 |  |
| `status_Petrify` | Chain #A0A0A0 Halo/Rivet | 석화 | 상태 이상 |  |
| `status_Poison` | Skull #60D040 Halo/Rivet | 중독 | 상태 이상 |  |
| `status_Silence` | Chain #F0E0A0 Halo/Rivet | 침묵 | 상태 이상 |  |
| `status_Slow` | Boot #8098C8 Halo/Rivet +Down | 둔화 | 상태 이상 |  |
| `status_Stun` | Star #F0E040 Halo/Rivet | 스턴 | 상태 이상 |  |
| `status_Weaken` | Fist #A8A060 Halo/Rivet +Down | 쇠약 | 상태 이상 |  |

## 패턴 분류 (6)

`SoulDescribe.Category`

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `category_Attack` | Sword #F06040 Split/Double | 공격 | 패턴 분류 |  |
| `category_Chain` | Chain #F0A040 Split/Double | 연계 | 패턴 분류 |  |
| `category_Defense` | Shield #5090F0 Split/Double | 방어 | 패턴 분류 |  |
| `category_Encounter` | Eye #F0C040 Split/Double | 조우 | 패턴 분류 |  |
| `category_Movement` | Boot #60D080 Split/Double | 이동 | 패턴 분류 |  |
| `category_Support` | Aura #70D0B0 Split/Double | 보조 | 패턴 분류 |  |

## 직업 (8)

`SoulIconSet.JobKey`

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `job_archer` | Bow #C0E070 Burst/Round | 궁수 | 직업 배지 |  |
| `job_fighter` | Fist #F06040 Burst/Round | 투사 | 직업 배지 |  |
| `job_guardian` | Shield #6090E0 Burst/Round | 수호자 | 직업 배지 |  |
| `job_mage` | Spiral #A070F0 Burst/Round | 마법사 | 직업 배지 |  |
| `job_pathfinder` | Eye #60D080 Burst/Round | 길잡이 | 직업 배지 |  |
| `job_priest` | Cross #F0E080 Burst/Round | 성직자 | 직업 배지 |  |
| `job_summoner` | Aura #80F0D0 Burst/Round | 소환사 | 직업 배지 |  |
| `job_swordsman` | Sword #E8E8F0 Burst/Round | 검사 | 직업 배지 |  |

## 패턴 (행동) (51)

이름 = 패턴 에셋 Id · 쓰는 곳 = 그 패턴을 가진 용병·몬스터·영혼

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `pattern_AlertShot` | Bow #F0E060 Diagonal/Double +Star | 경계 사격 | 분류 조우 · 무기 bow | 루카 (길잡이) |
| `pattern_Ambush` | Skull #9060D0 Diagonal/Double +Bolt | 암습 | 분류 공격 · Pierce | 다크엘프 암살자, 다크엘프 영혼, 다크엘프(정제) 영혼, 카론 (투사), 크로우 (인간 길잡이) |
| `pattern_AnkleStrike` | Boot #8098C8 Diagonal/Double +Down | 발목 공격 | 분류 공격 · Slash | 리아 (검사), 아샤 (투사) |
| `pattern_ApplyPoison` | Drop #60D040 Diagonal/Double +Plus | 독 바르기 | 분류 보조 | 누아 (엘프 투사), 늪의 군주 영혼, 늪의 군주(정제) 영혼, 카론 (투사) |
| `pattern_Approach` | Boot #60D080 Diagonal/Double | 접근 | 분류 이동 | 각성한 결정 골렘, 각성한 늪의 군주, 각성한 뼈의 왕, 각성한 심연의 군주, 각성한 유적 수호자, 각성한 타락한 반신 외 42 |
| `pattern_Bow` | Bow #C0E070 Diagonal/Double | 활쏘기 | 분류 공격 · 무기 bow · Pierce | 개구리인 사냥꾼, 고블린 궁수, 고블린 궁수 영혼, 고블린 궁수(정제) 영혼, 곡궁, 사냥꾼의 장궁 외 3 |
| `pattern_CatchBreath` | Pulse #90D0A0 Diagonal/Double +Clock | 숨 돌리기 | 분류 보조 |  |
| `pattern_Charge` | Horn #F07040 Diagonal/Double +Bolt | 돌진 | 분류 공격 · Impact | 각성한 화염 드라코, 멧돼지 영혼, 멧돼지(정제) 영혼, 불도마뱀, 올라프 (드워프 수호자), 용암 멧돼지 외 1 |
| `pattern_Claw` | Skull #E06060 Diagonal/Double | 할퀴기 | 분류 공격 · 무기 claw · Slash | 사냥 칼, 카론 (투사) |
| `pattern_ComboFinish` | Fist #F0A040 Diagonal/Double +Star | 연타 마무리 | 분류 연계 | 라그나 (투사), 카론 (투사), 하쿠 (수인 투사) |
| `pattern_Counter` | Sword #5090F0 Diagonal/Double +Bolt | 받아치기 | 분류 방어 · Slash | 도마뱀인 영혼, 도마뱀인(정제) 영혼, 세이라 (인간 검사), 수인 |
| `pattern_Cover` | Shield #80B0E0 Diagonal/Double +Plus | 엄폐 | 분류 방어 | 도윤 (수호자) |
| `pattern_Dodge` | Boot #70C0F0 Diagonal/Double +Up | 회피 | 분류 방어 | 개구리인 사냥꾼, 늑대인간, 다크엘프 암살자, 도마뱀인, 야수인 사냥꾼, 엘프 외 2 |
| `pattern_DoubleThrust` | Arrows #F0A040 Diagonal/Double +Plus | 연속 찌르기 | 분류 공격 · Pierce | 그림자 늑대 영혼, 그림자 늑대(정제) 영혼, 레온 (검사), 카밀라 (인간 검사) |
| `pattern_DreadBolt` | Skull #B080F0 Diagonal/Double +Bolt | 공포탄 | 분류 공격 · Arcane | 뼈의 왕 영혼, 뼈의 왕(정제) 영혼, 해골 마법사, 해골 마법사 영혼, 해골 마법사(정제) 영혼 |
| `pattern_Encourage` | Banner #F0C040 Diagonal/Double +Up | 격려 | 분류 보조 | 도윤 (수호자), 루카 (길잡이) |
| `pattern_Escort` | Shield #60D080 Diagonal/Double +Up | 호위 | 분류 이동 | 고대 석상 영혼, 고대 석상(정제) 영혼 |
| `pattern_EvadeFollowup` | Boot #F0A040 Diagonal/Double +Bolt | 회피 반격 | 분류 연계 | 레온 (검사), 루카 (길잡이) |
| `pattern_FireSpit` | Flame #F07030 Diagonal/Double | 불씨 뱉기 | 분류 공격 · Fire | 불 슬라임, 불 슬라임 영혼, 불 슬라임(정제) 영혼 |
| `pattern_FirstAid` | Cross #70E090 Diagonal/Double +Plus | 응급 처치 | 분류 보조 | 로사 (성직자), 루카 (길잡이) |
| `pattern_Flank` | Arrows #60D080 Diagonal/Double +Star | 측면 이동 | 분류 이동 | 그림자 늑대 영혼, 그림자 늑대(정제) 영혼, 늑대인간, 다크엘프 암살자, 수인, 야수인 사냥꾼 |
| `pattern_FrostSpit` | Drop #80D0F0 Diagonal/Double | 서리 뱉기 | 분류 공격 · Cold | 얼음 슬라임, 얼음 슬라임 영혼, 얼음 슬라임(정제) 영혼 |
| `pattern_Guard` | Shield #5090F0 Diagonal/Double | 방패 막기 | 분류 방어 | 각성한 결정 골렘, 각성한 늪의 군주, 각성한 유적 수호자, 각성한 호수의 주인, 결정 골렘, 고대 석상 외 19 |
| `pattern_GuardThrust` | Shield #F0A040 Diagonal/Double +Bolt | 막고 찌르기 | 분류 연계 | 고르 (드워프 수호자), 리아 (검사), 바론 (수호자) |
| `pattern_KeepDistance` | Eye #60D080 Diagonal/Double +Minus | 거리 유지 | 분류 이동 | 개구리인 사냥꾼, 고블린 주술사, 루카 (길잡이), 마리엘 (성직자), 불도마뱀 주술사, 세라 (마법사) 외 8 |
| `pattern_Kick` | Boot #F0A040 Diagonal/Double +Bolt | 발차기 | 분류 공격 · Impact | 올라프 (드워프 수호자), 하쿠 (수인 투사) |
| `pattern_Kihap` | Horn #F0C040 Diagonal/Double +Bolt | 기합 | 분류 보조 | 리아 (검사), 세라핀 (인간 성직자) |
| `pattern_Kite` | Boot #60D0C0 Diagonal/Double +Down | 치고 빠지기 | 분류 이동 | 개구리인 영혼, 개구리인(정제) 영혼, 고블린 궁수, 고블린 궁수 영혼, 고블린 궁수(정제) 영혼, 리라 (엘프 궁수) 외 4 |
| `pattern_KiteMaster` | Boot #60D0C0 Diagonal/Double +Star | 치고 빠지기 강화 | 분류 이동 | 아우라 (엘프 길잡이), 에단 (길잡이) |
| `pattern_MagicCast` | Spiral #A070F0 Diagonal/Double | 마법 시전 | 분류 공격 | 고블린 주술사 영혼, 고블린 주술사(정제) 영혼, 불도마뱀 주술사 영혼, 불도마뱀 주술사(정제) 영혼, 어인 물술사 영혼, 어인 물술사(정제) 영혼 외 2 |
| `pattern_ManaBolt` | Bolt #8080F0 Diagonal/Double | 마력탄 | 분류 공격 · Arcane | 고블린 주술사, 불도마뱀 주술사, 악마 주술사, 어인 물술사, 흡혈 마도사 |
| `pattern_ManaBreath` | Drop #4080F0 Diagonal/Double +Up | 마력 호흡 | 분류 보조 | 벨라 (마법사), 세라 (마법사), 이솔데 (마법사) |
| `pattern_Meditate` | Aura #6090F0 Diagonal/Double +Plus | 명상 | 분류 보조 |  |
| `pattern_NatureCommunion` | Aura #80F0A0 Diagonal/Double +Up | 자연 교감 | 분류 보조 | 이리스 (소환사) |
| `pattern_PoisonArrow` | Bow #70D040 Diagonal/Double +Down | 독화살 | 분류 공격 · 무기 bow · Pierce | 시안 (엘프 길잡이) |
| `pattern_PoisonSting` | Drop #70D040 Diagonal/Double | 독침 | 분류 공격 · Pierce | 독 슬라임, 독 슬라임 영혼, 독 슬라임(정제) 영혼, 역병 슬라임 |
| `pattern_Prayer` | Cross #F0E080 Diagonal/Double +Up | 기도 | 분류 보조 | 마리엘 (성직자) |
| `pattern_Punch` | Fist #F09030 Diagonal/Double | 주먹질 | 분류 공격 · 무기 fist · Impact | 철권갑 |
| `pattern_Rake` | Fist #F05050 Diagonal/Double +Star | 연속 할퀴기 | 분류 공격 · 무기 claw · Slash | 킨 (수인 투사) |
| `pattern_Roll` | Spiral #70C0F0 Diagonal/Double | 구르기 | 분류 방어 | 고블린 궁수, 세린 (검사), 아르테 (엘프 검사) |
| `pattern_RollSlash` | Spiral #F05050 Diagonal/Double +Bolt | 구르며 베기 | 분류 연계 · Slash | 세린 (검사), 아르테 (엘프 검사) |
| `pattern_Rush` | Boot #F0C040 Diagonal/Double +Bolt | 돌입 | 분류 이동 | 라그나 (투사), 멧돼지 영혼, 멧돼지(정제) 영혼, 미라 (투사), 펜리 (수인 투사) |
| `pattern_SecondWind` | Pulse #F0C040 Diagonal/Double +Up | 호흡 조절 | 분류 보조 | 리아 (검사), 에단 (길잡이) |
| `pattern_Slash` | Sword #F05050 Diagonal/Double | 베기 | 분류 공격 · Slash | 강철 장검, 기사의 검, 대검, 리아 (검사), 반신의 대검, 수호자의 대검 외 5 |
| `pattern_SpellFocus` | Spiral #A070F0 Diagonal/Double +Up | 주문 집중 | 분류 보조 | 세라 (마법사) |
| `pattern_Sprint` | Boot #F0E060 Diagonal/Double +Up | 질주 | 분류 보조 |  |
| `pattern_Swing` | Anvil #F09030 Diagonal/Double | 휘두르기 | 분류 공격 · Impact | 각성한 결정 골렘, 각성한 늪의 군주, 각성한 뼈의 왕, 각성한 심연의 군주, 각성한 유적 수호자, 각성한 타락한 반신 외 46 |
| `pattern_Taunt` | Horn #E04040 Diagonal/Double +Up | 위협 | 분류 보조 | 바론 (수호자), 토르 (수호자) |
| `pattern_ThrowingKnife` | Sword #C0C0E0 Diagonal/Double +Up | 투척 단검 | 분류 공격 · Pierce |  |
| `pattern_Thrust` | Arrows #E0D060 Diagonal/Double | 찌르기 | 분류 공격 · Pierce | 개구리인 창병, 그림자 늑대, 그림자 단검, 녹슨 단검, 야수인 사냥꾼, 어인 창병 외 3 |
| `pattern_Whirl` | Spiral #F05050 Diagonal/Double +Star | 회전 베기 | 분류 공격 · Slash | 가일 (인간 검사), 각성한 심연의 군주, 각성한 타락한 반신, 심연의 군주, 오크 영혼, 오크(정제) 영혼 외 1 |

## 용병 스킬 (63)

발동 조건 · 피해 속성 — 설명(있으면). `+`(Plus) 판은 같은 그림을 쓴다

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `skill_aimed_shot` | Eye #F0D060 Burst/Double +Star | 조준 사격 | 사거리 안 · Pierce · 직업 궁수 — 숨을 참고 오래 겨눈 한 발. 급소를 꿰뚫고 몸을 밀어냅니다. | 브란 (인간 궁수), 실베인 (엘프 궁수) |
| `skill_alert_shot` | Bow #F0D060 Burst/Double +Up | 경계 사격 | 적 발견 시 · Pierce | 나일 (인간 길잡이), 레이나 (엘프 길잡이), 루카 (길잡이), 린 (길잡이), 메이 (엘프 길잡이), 바텔 (드워프 길잡이) 외 10 |
| `skill_arcane_burst` | Star #A070F0 Burst/Double +Bolt | 비전 폭발 | Arcane · 직업 마법사 — 남은 마력을 모두 터뜨립니다. 많이 남았을수록 강합니다. | 노바 (엘프 마법사) |
| `skill_arrow_rain` | Arrows #F0D060 Burst/Double +Down | 화살비 | 사거리 안 · Pierce · 직업 궁수 — 하늘로 쏘아 올린 화살이 한 곳에 비처럼 쏟아집니다. | 리라 (엘프 궁수), 실베인 (엘프 궁수), 호크 (인간 궁수) |
| `skill_bastion` | Shield #FFC040 Halo/Rivet +Star | 불괴의 성채 | 전투 중 아군 지원 · 직업 수호자 — 바론의 비기. 동료를 성벽처럼 단단히 하고, 그들이 받는 피해의 40%를 대신 받습니다. | 바론 (수호자) |
| `skill_battle_focus` | Eye #F0C040 Burst/Double +Up | 전장의 집중 | 사거리 안 — 싸움에 온 신경을 모아 더 정확하고 날카롭게 칩니다. | 가렛 (인간 검사), 가르 (수인 투사), 가일 (인간 검사), 두란 (드워프 검사), 레온 (검사), 레이나 (엘프 길잡이) 외 20 |
| `skill_blessed_rain` | Drop #F0E080 Burst/Double +Star | 축복의 비 | 전투 중 아군 지원 · 직업 성직자 — 넓게 내리는 축복의 비. 곁의 모두가 조금씩, 여러 번 치유됩니다. |  |
| `skill_blizzard` | Pulse #70B0F0 Burst/Double +Down | 눈보라 | Cold · 직업 마법사 — 넓은 곳에 눈보라를 일으켜 얼리고 느리게 합니다. | 노바 (엘프 마법사), 모르간 (인간 마법사), 에이단 (엘프 마법사) |
| `skill_chain_lightning` | Bolt #F0F070 Burst/Double +Bolt | 연쇄 번개 | 사거리 안 · Lightning · 직업 마법사 — 번개가 적에서 적으로 튕겨 나갑니다. | 노바 (엘프 마법사), 아스타로 (엘프 마법사), 자하라 (인간 마법사), 테론 (인간 마법사) |
| `skill_confusion` | Spiral #C080F0 Burst/Double +Down | 혼란의 주문 | 직업 마법사 — 적의 정신을 흐려 누가 적인지 모르게 합니다. | 실비아 (엘프 마법사) |
| `skill_consecrate` | Sword #F0E080 Burst/Double +Star | 축성 | 전투 중 아군 지원 · 직업 성직자 — 동료의 무기를 축성합니다. 망자에게 더 깊이 박히고 두려움을 잊게 합니다. | 가브리엘 (인간 성직자), 엘레나 (성직자), 하린 (인간 성직자) |
| `skill_curse_weakness` | Skull #A060D0 Burst/Double +Down | 약화의 저주 |  | 네이트 (인간 마법사), 모르간 (인간 마법사), 벨리안 (인간 마법사), 세라 (마법사) |
| `skill_execution` | Skull #F05050 Burst/Double +Bolt | 처형 | 사거리 안 · Slash · 직업 검사 — 쓰러지기 직전의 적을 확실히 끝냅니다. | 가일 (인간 검사), 리아 (검사), 세린 (검사), 아르테 (엘프 검사), 하르겐 (드워프 검사) |
| `skill_fire_bolt` | Flame #F07030 Burst/Double | 화염탄 | Fire | 네이트 (인간 마법사), 노바 (엘프 마법사), 루시 (인간 마법사), 모르간 (인간 마법사), 벨라 (마법사), 벨리안 (인간 마법사) 외 11 |
| `skill_fire_enchant` | Flame #F07030 Burst/Double +Plus | 화염 부여 | 전투 중 아군 지원 | 세라 (마법사) |
| `skill_fire_wall` | Flame #FF7040 Burst/Double +Star | 화염 벽 | 사거리 안 · Fire · 직업 마법사 — 앞으로 일직선의 불길을 세웁니다. 지나가는 적은 불에 탑니다. |  |
| `skill_frenzy` | Heart #F04040 Burst/Double +Up | 광폭화 | HP 35% 이하 · 직업 투사 — 쓰러지기 직전, 피에 굶주린 광기에 몸을 맡깁니다. | 가르 (수인 투사), 미라 (투사), 아샤 (투사), 카론 (투사), 킨 (수인 투사), 하쿠 (수인 투사) |
| `skill_frost_enchant` | Pulse #70D0F0 Burst/Double +Plus | 냉기 부여 | 전투 중 아군 지원 | 루시 (인간 마법사), 세라 (마법사), 오스카 (인간 마법사), 피피 (엘프 마법사) |
| `skill_frost_prison` | Pulse #90E0FF Burst/Double +Clock | 빙결 감옥 | 직업 마법사 — 대상을 얼음 속에 가둡니다. | 벨리안 (인간 마법사), 에이단 (엘프 마법사) |
| `skill_frost_shard` | Pulse #70D0F0 Burst/Double | 서리 파편 | Cold | 세라 (마법사), 오르간 (마법사), 이솔데 (마법사) |
| `skill_gravity_well` | Spiral #B080FF Burst/Double +Star | 중력장 | 사거리 안 · Arcane · 직업 마법사 — 한 점에 중력을 모읍니다. 주변의 적이 한가운데로 끌려와 느려집니다. |  |
| `skill_ground_slam` | Anvil #C060F0 Burst/Double +Bolt | 대지 강타 | 사거리 안 · Impact |  |
| `skill_guardian_cry` | Banner #70B0F0 Burst/Double +Plus | 수호의 함성 | 전투 중 아군 지원 · 직업 수호자 — 함성으로 동료의 몸과 마음을 단단히 합니다. | 바론 (수호자), 브룬힐트 (드워프 수호자), 아이기스 (인간 수호자) |
| `skill_haste` | Boot #F0E060 Burst/Double +Up | 신속 | 전투 중 아군 지원 | 노엘 (엘프 성직자), 세라 (마법사), 아스타로 (엘프 마법사), 오스카 (인간 마법사), 피피 (엘프 마법사) |
| `skill_healing_light` | Cross #F0E080 Burst/Double +Plus | 치유의 빛 | 아군 위기 · 직업 성직자 | 가브리엘 (인간 성직자), 노엘 (엘프 성직자), 로사 (성직자), 루시엘 (인간 성직자), 마그다 (인간 성직자), 마리엘 (성직자) 외 9 |
| `skill_heaven_blade` | Sword #FFC040 Halo/Rivet +Star | 천검 | 사거리 안 · Slash · 직업 검사 — 레온의 비기. 마력을 실어 한순간에 주변의 모든 적을 베고 깊은 상처를 남깁니다. | 레온 (검사) |
| `skill_holy_shield` | Shield #F0E080 Burst/Double +Star | 신성한 방패 | 아군 위기 · 직업 성직자 — 공격받는 동료를 빛의 방패로 감쌉니다. 방패가 먼저 피해를 받아냅니다. |  |
| `skill_holy_touch` | Cross #F0E0A0 Burst/Double +Plus | 성스러운 손길 | 아군 위기 | 엘레나 (성직자) |
| `skill_ice_lance` | Arrows #80D0FF Burst/Double +Star | 얼음 창 | 사거리 안 · Cold · 직업 마법사 — 얼음 창이 일직선 위의 적을 모두 꿰뚫고 얼립니다. |  |
| `skill_iron_wall` | Shield #B0B8C8 Burst/Double +Up | 철벽 | HP 35% 이하 · 직업 수호자 — 무너지기 직전, 온몸을 굳혀 버팁니다. 적의 시선도 끌어옵니다. | 고르 (드워프 수호자), 세바스찬 (인간 수호자), 아이기스 (인간 수호자) |
| `skill_issen` | Sword #F0F0FF Burst/Double +Bolt | 일섬 | 사거리 안 · Slash · 직업 검사 — 숨을 고른 뒤 단 한 번에 벱니다. 마력을 쏟는 검사의 비기. | 레온 (검사), 리아 (검사), 볼크 (인간 검사), 세이라 (인간 검사), 아르테 (엘프 검사), 이안 (엘프 검사) |
| `skill_judgment` | Star #F0E080 Burst/Double +Bolt | 심판의 빛 | Arcane · 직업 성직자 — 하늘의 빛으로 적을 태우고 겁먹게 합니다. | 가브리엘 (인간 성직자) |
| `skill_leap_shockwave` | Anvil #F0A040 Burst/Double +Bolt | 도약 충격파 | 사거리 안 · Impact | 토르 (수호자) |
| `skill_life_blessing` | Heart #F0E080 Burst/Double +Up | 생명의 축복 | 전투 중 아군 지원 · 직업 성직자 — 동료의 몸에 생명력을 불어넣어 상처가 저절로 아물게 합니다. | 세라핀 (인간 성직자), 아그네스 (인간 성직자) |
| `skill_mana_bolt` | Bolt #8080F0 Burst/Double | 마력탄 | Arcane | 이솔데 (마법사) |
| `skill_mana_shield` | Shield #6080F0 Burst/Double +Plus | 마나 보호막 | 사거리 안 · 직업 마법사 — 싸움이 시작되면 마력의 막을 둘러 받는 피해 일부를 MP로 막습니다. | 루멘 (엘프 수호자), 아스타로 (엘프 마법사), 테론 (인간 마법사) |
| `skill_meteor` | Flame #FFC040 Halo/Rivet +Star | 운석 | Fire · 직업 마법사 — 이솔데의 비기. 긴 주문 끝에 하늘에서 불타는 바위를 떨어뜨립니다. | 이솔데 (마법사) |
| `skill_miracle` | Star #FFC040 Halo/Rivet +Star | 기적 | 아군 사망 · 직업 성직자 — 엘레나의 비기. 쓰러진 동료 모두를 일으키고 모두의 상처를 어루만집니다. | 엘레나 (성직자) |
| `skill_pack_call` | Horn #FFC040 Halo/Rivet +Star | 무리의 부름 | 사거리 안 · Slash · 직업 투사 — 라그나의 비기. 늑대 영혼들을 불러 한동안 주변의 적을 쉴 새 없이 물어뜯게 합니다. | 라그나 (투사) |
| `skill_petrify_gaze` | Eye #A09070 Burst/Double +Down | 석화의 시선 | 직업 마법사 — 눈을 마주친 적을 돌로 굳힙니다. | 실비아 (엘프 마법사), 자하라 (인간 마법사) |
| `skill_piercing_shot` | Arrows #F0D060 Burst/Double +Bolt | 관통 사격 | 사거리 안 · Pierce · 직업 길잡이 — 마력을 실은 화살이 일직선 위의 적을 모두 꿰뚫습니다. | 아우라 (엘프 길잡이), 유나 (길잡이) |
| `skill_pin_shot` | Chain #F0D060 Burst/Double +Down | 발 묶기 | 사거리 안 · Pierce · 직업 궁수 — 다리를 노린 화살. 맞은 적은 한동안 제대로 걷지 못합니다. | 호크 (인간 궁수) |
| `skill_prayer` | Cross #F0E080 Burst/Double +Up | 축복의 기도 | 전투 중 아군 지원 · 직업 성직자 — 기도로 주변 동료를 치유하고 상처가 아물게 합니다. | 노엘 (엘프 성직자), 루시엘 (인간 성직자) |
| `skill_purify` | Drop #A0F0E0 Burst/Double +Plus | 정화 | 아군 위기 · 직업 성직자 — 동료에게 걸린 독·출혈·저주를 모두 걷어냅니다. | 마그다 (인간 성직자), 마리엘 (성직자), 톰 (인간 성직자), 필립 (인간 성직자) |
| `skill_quick_shot` | Bow #F0D060 Burst/Double +Bolt | 속사 | 사거리 안 · Pierce · 직업 궁수 — 시위를 당기자마자 놓습니다. 가볍지만 쉼 없이 날아갑니다. | 데일 (인간 궁수), 리라 (엘프 궁수), 미나 (인간 궁수), 브란 (인간 궁수), 실라스 (궁수), 실베인 (엘프 궁수) 외 2 |
| `skill_rage_charge` | Horn #E07040 Burst/Double +Bolt | 분노의 돌격 | 사거리 안 · Impact |  |
| `skill_renewal_vow` | Heart #F0E080 Burst/Double +Star | 재생의 서약 | 아군 위기 · 직업 성직자 — 가장 다친 동료의 몸에 서약을 새깁니다. 한동안 상처가 스스로 아뭅니다. |  |
| `skill_resurrection` | Star #FFF0A0 Burst/Double +Up | 소생 | 아군 사망 · 직업 성직자 | 루시엘 (인간 성직자) |
| `skill_roar` | Horn #C080F0 Burst/Double +Down | 포효 | 사거리 안 · 직업 투사 — 짐승의 포효로 주변의 적을 겁먹게 합니다. | 가르 (수인 투사), 그롬 (수인 투사), 누아 (엘프 투사), 라그나 (투사), 미라 (투사), 바하르 (수인 투사) 외 10 |
| `skill_sacrifice` | Heart #F0E080 Burst/Double +Down | 희생 | 아군 위기 · 직업 성직자 — 자신의 생명을 덜어 쓰러져 가는 동료를 살립니다. | 이브 (인간 성직자) |
| `skill_sanctuary` | Aura #F0E080 Burst/Double +Clock | 성역 | 사거리 안 · 직업 성직자 — 발밑에 성역을 펼쳐 안에 있는 동료를 계속 치유합니다. | 아리아 (엘프 성직자) |
| `skill_shortcut` | Boot #FFC040 Halo/Rivet +Star | 지름길 | 상시 · 직업 길잡이 — 에단의 비기. 물러날 때, 아는 길로 파티를 곧장 출구 곁으로 데려갑니다. | 에단 (길잡이) |
| `skill_slow_spell` | Hourglass #8098C8 Burst/Double +Down | 둔화 |  | 네이트 (인간 마법사), 세라 (마법사), 알마 (엘프 마법사) |
| `skill_smoke_bomb` | Aura #A0A0B0 Burst/Double +Down | 연막탄 | HP 35% 이하 · 직업 길잡이 — 위기에 연막을 터뜨려 적을 혼란에 빠뜨리고 몸을 뺍니다. | 시안 (엘프 길잡이), 에단 (길잡이), 크로우 (인간 길잡이) |
| `skill_summon_fire` | Flame #FF9040 Radial/Double +Star | 불의 정령 | 사거리 안 · Fire · 직업 소환사 — 불의 정령을 곁에 부릅니다. 가까운 적에게 불덩이를 쏘아 태웁니다. | 네레아 (엘프 소환사), 루미 (엘프 소환사), 소라 (인간 소환사), 에리스 (엘프 소환사), 엠버 (엘프 소환사), 오도 (인간 소환사) 외 2 |
| `skill_summon_frost` | Drop #80D0FF Radial/Double +Star | 얼음 정령 | 사거리 안 · Cold · 직업 소환사 — 얼음 정령을 곁에 부릅니다. 서리 조각으로 적의 발을 얼립니다. | 네레아 (엘프 소환사), 에리스 (엘프 소환사), 엠버 (엘프 소환사) |
| `skill_summon_light` | Star #FFE080 Radial/Double +Up | 빛의 정령 | 사거리 안 · 직업 소환사 — 빛의 정령을 곁에 부릅니다. 곁의 가장 다친 동료를 조금씩 치유합니다. | 에리스 (엘프 소환사), 카엘 (인간 소환사) |
| `skill_summon_wind` | Spiral #80F0C8 Radial/Double +Star | 바람 늑대 | 사거리 안 · Wind · 직업 소환사 — 바람의 늑대를 곁에 부릅니다. 약하지만 쉴 새 없이 물어뜯습니다. | 오도 (인간 소환사), 카엘 (인간 소환사) |
| `skill_taunt` | Banner #F05050 Burst/Double +Up | 도발 | 적 발견 시 | 고든 (드워프 수호자), 고르 (드워프 수호자), 그레타 (인간 수호자), 도윤 (수호자), 루멘 (엘프 수호자), 무쇠 (드워프 수호자) 외 9 |
| `skill_thunder_strike` | Bolt #FFE060 Burst/Double +Star | 낙뢰 | 사거리 안 · Lightning · 직업 마법사 — 긴 주문 끝에 하늘에서 벼락이 내리꽂힙니다. 맞은 적은 잠시 움직이지 못합니다. |  |
| `skill_trap` | Chain #C0A060 Burst/Double +Down | 덫 설치 | 적 발견 시 · Pierce · 직업 길잡이 — 적을 발견하면 발밑에 덫을 놓습니다. 밟은 적은 묶이고 다칩니다. | 나일 (인간 길잡이), 린 (길잡이), 바텔 (드워프 길잡이) |
| `skill_war_cry` | Banner #F07040 Burst/Double +Up | 전투 함성 | 전투 중 아군 지원 — 우렁찬 함성으로 주변 동료의 공격에 힘을 싣습니다. | 가일 (인간 검사), 그레타 (인간 수호자), 누아 (엘프 투사), 도윤 (수호자), 라그나 (투사), 로한 (인간 검사) 외 7 |
| `skill_ward_prayer` | Shield #F0E080 Burst/Double +Up | 수호의 기도 | 전투 중 아군 지원 · 직업 성직자 — 기도의 막으로 주변 동료를 감싸 몸과 마음을 지킵니다. | 로사 (성직자), 마그다 (인간 성직자), 아리아 (엘프 성직자), 이브 (인간 성직자) |

## 영혼 스킬 (58)

몬스터 영혼을 흡수하면 얻는다. 정제(Refined) 판은 같은 그림을 쓴다

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `skill_soul_abyss_gate` | Spiral #6020A0 Halo/Rivet +Star | 심연의 문 | 사거리 안 · Arcane — 심연의 군주의 권능. 심연을 열어 주변 적을 빨아들인 뒤 터뜨립니다. | 각성한 심연의 군주, 심연의 군주, 심연의 군주 영혼, 심연의 군주(정제) 영혼 |
| `skill_soul_acid_pool` | Drop #70D040 Split/Cut | 독액 웅덩이 | 사거리 안 · Poison — 독액을 흘려 웅덩이를 만듭니다. 안에 선 적은 중독됩니다. | 독 슬라임 영혼, 독 슬라임(정제) 영혼 |
| `skill_soul_agony_curse` | Skull #902060 Split/Cut | 고통의 저주 | 사거리 안 — 대상에게 아물지 않는 상처를 새깁니다. | 악마 주술사 영혼, 악마 주술사(정제) 영혼 |
| `skill_soul_arrow_rain` | Arrows #C0A060 Split/Cut | 화살 세례 | 사거리 안 · Pierce — 대상 지점에 화살을 퍼붓습니다. | 고블린 궁수 영혼, 고블린 궁수(정제) 영혼 |
| `skill_soul_bat_form` | Boot #704060 Split/Cut | 박쥐 변신 | HP 35% 이하 — 위기에 박쥐 떼로 흩어져 몸을 빼냅니다. | 흡혈귀 영혼, 흡혈귀(정제) 영혼 |
| `skill_soul_beastform` | Horn #A07040 Split/Cut | 야수화 | 사거리 안 — 달의 피가 깨어나 한동안 짐승이 됩니다. | 늑대인간 영혼, 늑대인간(정제) 영혼 |
| `skill_soul_blood_pact` | Drop #D02040 Split/Cut | 피의 계약 | 사거리 안 — 한동안 준 피해만큼 피를 빨아들입니다. | 흡혈귀 영혼, 흡혈귀(정제) 영혼 |
| `skill_soul_blood_suck` | Drop #C02030 Split/Cut | 체액 흡수 | 사거리 안 · Bleed — 주변 적의 피를 빨아들여 제 것으로 만듭니다. | 핏빛 슬라임 영혼, 핏빛 슬라임(정제) 영혼 |
| `skill_soul_bog_summon` | Drop #508040 Halo/Rivet +Star | 늪 소환 | 사거리 안 · Poison — 늪의 군주의 권능. 대상 지점에 넓은 늪을 불러 적을 가라앉히고 썩게 합니다. | 각성한 늪의 군주, 늪의 군주, 늪의 군주 영혼, 늪의 군주(정제) 영혼 |
| `skill_soul_bone_breaker` | Fist #C08040 Split/Cut | 뼈 부수기 | 사거리 안 · Impact — 뼈째 부서지라 내리쳐 적을 약하게 만듭니다. | 오크 영혼, 오크(정제) 영혼 |
| `skill_soul_bone_rise` | Skull #E0E0D0 Split/Cut | 되살아나는 뼈 | HP 35% 이하 — 쓰러질 듯하면 뼈가 다시 맞춰져, 잠시 동안 쓰러질 피해를 한 번 버팁니다. | 해골 영혼, 해골(정제) 영혼 |
| `skill_soul_bone_shield` | Shield #E0E0D0 Split/Cut | 뼈 방패 | 사거리 안 — 뼈를 둘러 막고, 때린 자에게 되돌려줍니다. | 해골 영혼, 해골(정제) 영혼 |
| `skill_soul_bone_spear` | Sword #D0D0C0 Split/Cut | 뼈 창 | 사거리 안 · Pierce — 뼈를 창처럼 쏘아 일직선 위의 적을 꿰뚫습니다. | 해골 마법사 영혼, 해골 마법사(정제) 영혼 |
| `skill_soul_boulder_throw` | Anvil #A08060 Split/Cut | 바위 던지기 | 사거리 안 · Impact — 바위를 집어 던져 적을 쓰러뜨립니다. | 트롤 영혼, 트롤(정제) 영혼 |
| `skill_soul_crystal_reflect` | Star #A0F0F0 Split/Cut | 결정 반사 | 사거리 안 — 몸의 결정이 받은 마법의 일부를 시전자에게 되돌립니다. | 결정 골렘 영혼, 결정 골렘(정제) 영혼 |
| `skill_soul_crystal_wall` | Shield #80E0F0 Split/Cut | 결정 방벽 | 전투 중 아군 지원 — 결정을 솟게 해 주변 동료를 감쌉니다. | 결정 골렘 영혼, 결정 골렘(정제) 영혼 |
| `skill_soul_curse_doll` | Skull #A060D0 Split/Cut | 저주 인형 | 사거리 안 — 인형에 바늘을 꽂아 대상을 약하게 하고 겁에 질리게 합니다. | 고블린 주술사 영혼, 고블린 주술사(정제) 영혼 |
| `skill_soul_death_sentence` | Skull #8040C0 Halo/Rivet +Star | 죽음의 선고 | 사거리 안 — 뼈의 왕의 권능. 대상에게 죽음을 선고해 극한의 공포와 쇠약에 빠뜨립니다. | 각성한 뼈의 왕, 뼈의 왕, 뼈의 왕 영혼, 뼈의 왕(정제) 영혼 |
| `skill_soul_demon_pact` | Heart #B02020 Split/Cut | 악마의 계약 | 사거리 안 — 피를 바쳐 한동안 악마의 힘을 빌립니다. | 악마 영혼, 악마(정제) 영혼 |
| `skill_soul_devour` | Heart #806050 Split/Cut | 시체 먹기 | 처치 시 — 쓰러뜨린 적을 뜯어먹어 기운을 되찾습니다. | 구울 영혼, 구울(정제) 영혼 |
| `skill_soul_dive_bomb` | Bolt #FF8040 Halo/Rivet +Star | 비상 강하 | 사거리 안 · Fire — 화염 드라코의 권능. 높이 날아올라 대상에게 불타며 내리꽂힙니다. | 각성한 화염 드라코, 화염 드라코, 화염 드라코 영혼, 화염 드라코(정제) 영혼 |
| `skill_soul_dragon_breath` | Flame #FF5020 Halo/Rivet +Star | 용의 숨결 | 사거리 안 · Fire — 화염 드라코의 권능. 넓게 퍼지는 불길로 앞의 모든 것을 태웁니다. | 각성한 화염 드라코, 화염 드라코, 화염 드라코 영혼, 화염 드라코(정제) 영혼 |
| `skill_soul_dragon_scale` | Shield #4090D0 Halo/Rivet +Star | 수룡의 비늘 | 사거리 안 — 호수의 주인의 권능. 물의 비늘이 받는 피해를 마력으로 막고 마법을 튕겨냅니다. | 각성한 호수의 주인, 호수의 주인, 호수의 주인 영혼, 호수의 주인(정제) 영혼 |
| `skill_soul_dynamite` | Flame #E08030 Split/Cut | 폭약 설치 | 적 발견 시 · Impact — 적을 보면 발밑에 폭약을 묻습니다. 밟은 적은 날아갑니다. | 고블린 광부 영혼, 고블린 광부(정제) 영혼, 바텔 (드워프 길잡이) |
| `skill_soul_fire_breath` | Flame #F07030 Split/Cut | 화염 숨결 | 사거리 안 · Fire — 앞으로 불길을 뿜어 일직선 위의 적을 태웁니다. | 불도마뱀 영혼, 불도마뱀(정제) 영혼 |
| `skill_soul_flame_burst` | Flame #F06030 Split/Cut | 불꽃 폭발 | HP 35% 이하 · Fire — 위기에 몸 안의 불을 터뜨려 주변을 태웁니다. | 불 슬라임 영혼, 불 슬라임(정제) 영혼 |
| `skill_soul_gods_wrath` | Bolt #FFE060 Halo/Rivet +Star | 신의 분노 | 사거리 안 · Lightning — 타락한 반신의 권능. 하늘을 갈라 넓은 범위에 벼락을 떨어뜨립니다. | 각성한 타락한 반신, 타락한 반신, 타락한 반신 영혼, 타락한 반신(정제) 영혼 |
| `skill_soul_gore` | Horn #C05A40 Split/Cut | 엄니 들이받기 | 사거리 안 · Pierce — 엄니를 박아 넣고 치받아 적을 밀어내고 피를 흘리게 합니다. | 멧돼지 영혼, 멧돼지(정제) 영혼 |
| `skill_soul_hellfire_smash` | Flame #E03020 Split/Cut | 지옥불 강타 | 사거리 안 · Fire — 땅을 내리쳐 지옥불을 터뜨립니다. | 악마 영혼, 악마(정제) 영혼 |
| `skill_soul_ice_floor` | Pulse #90E0FF Split/Cut | 빙판 | 사거리 안 — 주변 바닥을 얼려 적의 발을 묶습니다. | 얼음 슬라임 영혼, 얼음 슬라임(정제) 영혼 |
| `skill_soul_lava_pool` | Flame #D04020 Split/Cut | 용암 웅덩이 | 사거리 안 · Fire — 대상 지점을 녹여 용암 웅덩이를 만듭니다. | 불도마뱀 주술사 영혼, 불도마뱀 주술사(정제) 영혼 |
| `skill_soul_legion_of_dead` | Soldiers #B0B0A0 Halo/Rivet +Star | 망자의 군세 | 사거리 안 · Slash — 뼈의 왕의 권능. 해골 병사들이 일어나 한동안 주변 적을 베어댑니다. | 각성한 뼈의 왕, 뼈의 왕, 뼈의 왕 영혼, 뼈의 왕(정제) 영혼 |
| `skill_soul_life_drain` | Heart #A02060 Split/Cut | 생명 흡수 | 사거리 안 · Arcane — 대상의 생명을 빨아들여 준 피해만큼 회복합니다. | 벨리안 (인간 마법사), 흡혈 마도사 영혼, 흡혈 마도사(정제) 영혼 |
| `skill_soul_light_barrier` | Aura #F0E080 Split/Cut | 빛의 방벽 | 전투 중 아군 지원 — 빛의 막으로 주변 동료를 마법과 공포에서 지킵니다. | 성소 수호자 영혼, 성소 수호자(정제) 영혼 |
| `skill_soul_molt` | Pulse #A0C080 Split/Cut | 탈피 | 사거리 안 — 허물을 벗어 몸에 걸린 모든 것을 떨쳐내고 잠시 날렵해집니다. | 도마뱀인 영혼, 도마뱀인(정제) 영혼 |
| `skill_soul_mud_roll` | Shield #A08050 Split/Cut | 진흙 뒹굴기 | HP 35% 이하 — 쓰러질 듯하면 진흙을 뒤집어써 가죽을 단단히 하고 상처를 다스립니다. | 멧돼지 영혼, 멧돼지(정제) 영혼 |
| `skill_soul_paralyze_claw` | Fist #90A060 Split/Cut | 마비 손톱 | 사거리 안 · Slash — 썩은 손톱이 파고들어 몸을 굳게 합니다. | 구울 영혼, 구울(정제) 영혼 |
| `skill_soul_pickpocket` | Coin #F0D060 Split/Cut | 소매치기 | 사거리 안 · Slash — 치는 김에 주머니를 텁니다. 맞힐 때마다 금화를 챙깁니다. | 고블린 광부 영혼, 고블린 광부(정제) 영혼, 코브 (인간 길잡이) |
| `skill_soul_plague_cloud` | Skull #80C040 Split/Cut | 역병 구름 | 사거리 안 — 역병을 내뿜어 주변 적을 중독시키고 쇠약하게 합니다. | 역병 슬라임 영혼, 역병 슬라임(정제) 영혼 |
| `skill_soul_plunder` | Coin #D0A040 Split/Cut | 약탈 본능 | 처치 시 — 적을 쓰러뜨릴 때마다 한동안 전리품과 금화를 더 챙깁니다. | 야수인 영혼, 야수인(정제) 영혼 |
| `skill_soul_seal` | Chain #F0E0A0 Split/Cut | 봉인 | 사거리 안 — 대상을 봉인해 잠시 아무 스킬도 쓰지 못하게 합니다. | 성소 수호자 영혼, 성소 수호자(정제) 영혼 |
| `skill_soul_shadow_arrow` | Bow #504080 Split/Cut | 그림자 화살 | 사거리 안 · Pierce — 그림자를 엮은 화살이 일직선 위의 적을 꿰뚫고 겁먹게 합니다. | 다크엘프 영혼, 다크엘프(정제) 영혼 |
| `skill_soul_shadow_hide` | Eye #404060 Split/Cut | 그림자 숨기 | 사거리 안 — 그림자에 녹아들어 잠시 눈에 띄지 않고, 다음 공격을 급소에 꽂습니다. | 다크엘프 영혼, 다크엘프(정제) 영혼, 크로우 (인간 길잡이) |
| `skill_soul_shadow_pounce` | Fist #6060A0 Split/Cut | 그림자 습격 | 사거리 안 · Slash — 그림자처럼 대상의 등 뒤로 뛰어들어 벱니다. | 그림자 늑대 영혼, 그림자 늑대(정제) 영혼 |
| `skill_soul_slime_spit` | Drop #80D0A0 Split/Cut | 점액 뱉기 | 사거리 안 · Poison — 끈적한 점액을 뱉어 적을 느리게 합니다. | 개구리인 영혼, 개구리인(정제) 영혼 |
| `skill_soul_soul_sap` | Spiral #6040A0 Split/Cut | 영혼 착취 | 사거리 안 · Arcane — 대상의 마력과 기력을 빼앗아 제 것으로 삼습니다. | 악마 주술사 영혼, 악마 주술사(정제) 영혼 |
| `skill_soul_splash` | Drop #60A0F0 Split/Cut | 물보라 | 사거리 안 · Wind — 물을 거세게 뿜어 주변 적을 밀어내고 발을 묶습니다. | 어인 영혼, 어인(정제) 영혼 |
| `skill_soul_split` | Drop #F08040 Split/Cut | 분열 | 사거리 안 · Fire — 몸에서 불씨 슬라임들이 떨어져 나와 한동안 주변 적을 태웁니다. | 불 슬라임 영혼, 불 슬라임(정제) 영혼 |
| `skill_soul_statue` | Anvil #A0A0A0 Split/Cut | 석상화 | HP 35% 이하 — 몸을 돌로 굳혀 거의 모든 피해를 버팁니다. 그동안은 움직이지 못합니다. | 고대 석상 영혼, 고대 석상(정제) 영혼, 고르 (드워프 수호자) |
| `skill_soul_swallow` | Skull #608040 Halo/Rivet +Star | 삼키기 | 사거리 안 · Poison — 늪의 군주의 권능. 대상을 통째로 삼켜 꼼짝 못 하게 하고 소화액으로 녹입니다. | 각성한 늪의 군주, 늪의 군주, 늪의 군주 영혼, 늪의 군주(정제) 영혼 |
| `skill_soul_tail_sweep` | Spiral #80A060 Split/Cut | 꼬리 휩쓸기 | 사거리 안 · Impact — 꼬리로 주변을 쓸어 적을 넘어뜨립니다. | 도마뱀인 영혼, 도마뱀인(정제) 영혼 |
| `skill_soul_tidal` | Pulse #4080F0 Split/Cut | 해일 | 사거리 안 · Cold — 물결을 일으켜 일직선 위의 적을 쓸어냅니다. | 어인 물술사 영혼, 어인 물술사(정제) 영혼 |
| `skill_soul_tongue_lash` | Chain #60C080 Split/Cut | 혀 휘감기 | 사거리 안 · Impact — 긴 혀로 멀리 있는 적을 낚아채 끌어옵니다. | 개구리인 영혼, 개구리인(정제) 영혼 |
| `skill_soul_troll_regen` | Heart #60C060 Split/Cut | 재생의 포효 | HP 35% 이하 — 트롤의 피가 끓어올라 상처가 눈에 보이게 아뭅니다. | 트롤 영혼, 트롤(정제) 영혼 |
| `skill_soul_void` | Eye #302050 Halo/Rivet +Star | 공허 | 사거리 안 · Arcane — 심연의 군주의 권능. 대상의 모든 강화를 지우고 입을 막습니다. | 각성한 심연의 군주, 심연의 군주, 심연의 군주 영혼, 심연의 군주(정제) 영혼 |
| `skill_soul_war_frenzy` | Banner #D05030 Split/Cut | 전쟁의 광기 | 사거리 안 — 광기로 날뛰어 적의 시선을 끌고 더 세게 칩니다. | 오크 영혼, 오크(정제) 영혼 |
| `skill_soul_whirlpool` | Spiral #4060D0 Halo/Rivet +Star | 소용돌이 | 사거리 안 · Cold — 호수의 주인의 권능. 소용돌이로 주변 적을 한 점으로 끌어모읍니다. | 각성한 호수의 주인, 호수의 주인, 호수의 주인 영혼, 호수의 주인(정제) 영혼 |
| `skill_soul_wolf_howl` | Horn #8090C0 Split/Cut | 늑대 울음 | 전투 중 아군 지원 — 무리를 부르는 울음. 주변 동료의 발과 손이 빨라집니다. | 그림자 늑대 영혼, 그림자 늑대(정제) 영혼 |

## 패시브 (종족·영혼) (41)

설명이 비어 있으면 발동 조건 · 상시 보너스로 대신 적는다

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `passive_abyss` | Crown #C02040 Plate/Notch +Bolt | 심연의 권능 | 상시 · 저체력 적 추가 피해 +0.3, 흡혈 +0.04, 연격 확률 +0.08 | 심연의 군주 영혼, 심연의 군주(정제) 영혼 |
| `passive_adaptability` | Gear #90C0F0 Plate/Notch | 적응력 | 상시 · 패턴 비용 +0.05 | 인간 |
| `passive_adrenaline` | Heart #F05050 Plate/Notch +Bolt | 아드레날린 | 상시 · 위기 시 비용 +0.3 | 라그나 (투사), 미라 (투사), 바하르 (수인 투사), 볼크 (인간 검사), 토르 (수호자) |
| `passive_battle_breath` | Skull #F0C040 Plate/Notch +Bolt | 전투 호흡 | 처치 시 | 아스타로 (엘프 마법사), 이솔데 (마법사), 카론 (투사) |
| `passive_blood_thirst` | Drop #E03040 Plate/Notch +Plus | 흡혈 | 상시 · 흡혈 +0.05 | 흡혈귀 영혼, 흡혈귀(정제) 영혼 |
| `passive_cartography` | Banner #F0C040 Plate/Notch +Star | 지도 제작 | 상시 | 루카 (길잡이) |
| `passive_crystal_hide` | Shield #90C0FF Plate/Notch +Plus | 결정 갑피 | 상시 · 넉백 저항 +0.4, 석화 내성 +0.5 | 결정 골렘 영혼, 결정 골렘(정제) 영혼 |
| `passive_death_lord` | Crown #E0D8C0 Plate/Notch +Star | 망자의 왕 | 상시 · 거부 (층마다 1회) +1, 공포 내성 +0.5, 부상 저항 +0.3 | 뼈의 왕 영혼, 뼈의 왕(정제) 영혼 |
| `passive_devour` | Heart #E04050 Plate/Notch +Plus | 포식 | 처치 시 | 핏빛 슬라임 영혼, 핏빛 슬라임(정제) 영혼 |
| `passive_effortless` | Bolt #F0E060 Plate/Notch +Star | 무념 동작 | 상시 · 무소모 확률 +0.15 | 레온 (검사), 아르테 (엘프 검사), 카론 (투사) |
| `passive_endurance` | Bolt #C0A060 Plate/Notch +Plus | 지구력 | 상시 · 최대 스태미나 +20 | 드워프 |
| `passive_execution` | Sword #C02030 Plate/Notch +Star | 처형 본능 | 상시 · 저체력 적 추가 피해 +0.25, 엘리트·보스 피해 +0.1 | 악마 영혼, 악마(정제) 영혼 |
| `passive_familiar_weapon` | Sword #C0C0E0 Plate/Notch +Down | 몸에 익은 무기 | 상시 · 연속 사용 비용 +0.2 | 리아 (검사) |
| `passive_fire_body` | Flame #F07030 Plate/Notch | 불꽃 체질 | 상시 · 화염 공격 +3, 화상 내성 +0.2 | 불 슬라임 영혼, 불 슬라임(정제) 영혼 |
| `passive_frenzy` | Fist #F04040 Plate/Notch +Bolt | 광폭 | 상시 · 연격 확률 +0.1, 위기 시 비용 +0.2 | 늑대인간 영혼, 늑대인간(정제) 영혼 |
| `passive_frog_legs` | Boot #80D060 Plate/Notch +Up | 개구리 다리 | 상시 · 회피 +0.05, 지친 걸음 속도 +0.2 | 개구리인 영혼, 개구리인(정제) 영혼 |
| `passive_frost_body` | Drop #80D0F0 Plate/Notch | 냉기 체질 | 상시 · 냉기 공격 +3, 냉기 내성 +0.2 | 얼음 슬라임 영혼, 얼음 슬라임(정제) 영혼 |
| `passive_hunter_instinct` | Skull #F08050 Plate/Notch | 사냥 본능 | 상시 · 저체력 적 추가 피해 +0.25 | 수인 |
| `passive_magma_scale` | Shield #F06030 Plate/Notch +Bolt | 용암 비늘 | 상시 · 가시 반사 +0.12, 화상 내성 +0.3 | 불도마뱀 영혼, 불도마뱀(정제) 영혼 |
| `passive_meditation` | Drop #80A8FF Plate/Notch +Up | 명상 | MP 회복 속도가 50% 빨라집니다. | 마리엘 (성직자), 명상, 세라 (마법사), 이리스 (소환사) |
| `passive_ore_sense` | Coin #F0D060 Plate/Notch +Star | 광맥 감각 | 상시 · 금화 획득 +0.15 | 고블린 광부 영혼, 고블린 광부(정제) 영혼, 무쇠 (드워프 수호자) |
| `passive_pathfinder_eye` | Eye #F0D060 Plate/Notch +Plus | 길잡이의 눈 | 상시 | 루카 (길잡이) |
| `passive_plague` | Drop #B080F0 Plate/Notch +Bolt | 역병 전파 | 명중 시 · 독 공격 +2 | 역병 슬라임 영혼, 역병 슬라임(정제) 영혼 |
| `passive_precise_senses` | Eye #90F0B0 Plate/Notch | 정교한 감각 | 상시 · 명중 +0.05 | 엘프 |
| `passive_rot_flesh` | Cross #90A070 Plate/Notch +Down | 썩은 살 | 상시 · 부상 저항 +0.3, 중독 내성 +0.3 | 구울 영혼, 구울(정제) 영혼 |
| `passive_scales` | Shield #60C0A0 Plate/Notch +Down | 비늘 몸놀림 | 상시 · 회피 +0.06 | 도마뱀인 영혼, 도마뱀인(정제) 영혼 |
| `passive_scent` | Eye #D0B070 Plate/Notch +Star | 전리품 냄새 | 상시 · 장비 드롭 +0.15 | 야수인 영혼, 야수인(정제) 영혼 |
| `passive_secret_paths` | Chain #C0A060 Plate/Notch +Up | 숨은 길 찾기 | 상시 | 루카 (길잡이) |
| `passive_soul_harvest` | Spiral #C090F0 Plate/Notch +Plus | 영혼 수확 | 상시 · 영혼 드롭 +0.15 | 악마 주술사 영혼, 악마 주술사(정제) 영혼 |
| `passive_staff_bound` | Spiral #A070F0 Plate/Notch +Down | 지팡이의 마력 | 마력은 지팡이를 타고 흐릅니다. 지팡이가 아닌 무기를 들면 마법 효과가 40% 줄어듭니다. | 마리엘 (성직자), 세라 (마법사), 이리스 (소환사) |
| `passive_stone_skin` | Shield #B0B0B0 Plate/Notch | 석피부 | 상시 · 내구도 +4 | 고대 석상 영혼, 고대 석상(정제) 영혼, 고르 (드워프 수호자), 바론 (수호자) |
| `passive_sturdy_build` | Anvil #C0A070 Plate/Notch | 단단한 체구 | 상시 · 넉백 저항 +0.4 | 드워프 |
| `passive_swamp_blood` | Drop #60B040 Plate/Notch +Up | 늪의 피 | 상시 · 독 공격 +5, 중독 내성 +0.5 | 늪의 군주 영혼, 늪의 군주(정제) 영혼 |
| `passive_tide_guard` | Aura #60B0F0 Plate/Notch | 조류의 가호 | 상시 · 화염 저항 +0.2, 냉기 저항 +0.2, 번개 저항 +0.2 | 어인 영혼, 어인(정제) 영혼 |
| `passive_tireless` | Boot #90D0A0 Plate/Notch +Up | 피로 무시 | 상시 · 지친 걸음 속도 +0.3 | 루카 (길잡이), 에단 (길잡이) |
| `passive_tracking` | Arrows #A0A0F0 Plate/Notch | 약점 추적 | 명중 시 | 그림자 늑대 영혼, 그림자 늑대(정제) 영혼, 아샤 (투사), 티크 (수인 투사) |
| `passive_troll_blood` | Heart #70C050 Plate/Notch +Up | 트롤의 피 | 상시 · 넉백 저항 +0.3, 부상 저항 +0.2 | 트롤 영혼, 트롤(정제) 영혼 |
| `passive_undying` | Skull #E0D8C0 Plate/Notch +Up | 불굴의 뼈 | 상시 · 거부 (층마다 1회) +1, 공포 내성 +0.3 | 해골 영혼, 해골(정제) 영혼 |
| `passive_venom_body` | Drop #70D040 Plate/Notch | 독성 체질 | 상시 · 재생력 +1 | 독 슬라임 영혼, 독 슬라임(정제) 영혼 |
| `passive_vital_spot` | Eye #F05050 Plate/Notch +Bolt | 급소 파악 | 상시 · 방어 무시 +0.15 | 다크엘프 영혼, 다크엘프(정제) 영혼 |
| `passive_war_breath` | Pulse #F0A040 Plate/Notch +Bolt | 전장의 숨결 | 상시 · 처치 시 스태미나 +0.15 | 오크 영혼, 오크(정제) 영혼 |

## 패시브 (용병 고유) (98)

모집 용병 한 명마다 하나 — 쓰는 곳 = 그 용병

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `passive_sig_aegis` | Shield #FFC040 Halo/Rivet +Star | 성벽의 맹세 | 5칸 안의 동료가 받는 피해의 20%를 늘 대신 받고, 부상이 30% 느리게 쌓입니다. | 아이기스 (인간 수호자) — 곁의 동료가 받는 상처를 늘 나눠 짊어집니다. |
| `passive_sig_aeris` | Crown #80A8FF Radial/Double +Star | 정령 군주 | MP를 쓰는 스킬의 효과가 20% 오르고 스킬 재사용 대기가 15% 줄어듭니다. | 에리스 (엘프 소환사) — 불과 얼음과 빛이 그녀를 따릅니다. |
| `passive_sig_agnes` | Cross #C8C8D0 Plate/Notch +Up | 간호 | 치유 스킬이 부상을 하나 더 치료합니다. | 아그네스 (인간 성직자) — 상처를 꼼꼼히 봅니다. |
| `passive_sig_aidan` | Aura #80A8FF Radial/Double +Star | 한기 | 공격에 냉기가 더해지고 거는 상태 이상이 한 단계 강해집니다. | 에이단 (엘프 마법사) — 숨결마저 얼어붙습니다. |
| `passive_sig_alma` | Aura #C8C8D0 Plate/Notch +Up | 약초 지식 | HP 재생이 1 오르고 회복력이 2 오릅니다. | 알마 (엘프 마법사) — 상처엔 약초가 최고라 믿습니다. |
| `passive_sig_aria` | Cross #FFC040 Halo/Rivet +Star | 생명의 노래 | 4칸 안의 동료 HP 재생이 3 오르고, 부상이 20% 느리게 쌓입니다. | 아리아 (엘프 성직자) — 노래가 들리는 동안 누구도 쉽게 쓰러지지 않습니다. |
| `passive_sig_arte` | Sword #FFC040 Halo/Rivet +Star | 월광 | 어두운 층에서 명중이 10%, 치명타 확률이 15% 오르고, 치명타 피해가 30% 늘어납니다. | 아르테 (엘프 검사) — 빛 없는 곳에서 더 날카로워지는 검. |
| `passive_sig_asha` | Eye #80A8FF Radial/Double +Star | 급소 사냥 | HP 35% 미만 적에게 근접 피해가 30%, 엘리트·보스에게 피해가 10% 늘어납니다. | 아샤 (투사) — 약한 곳을 노리는 추적자. 힘보다 눈입니다. |
| `passive_sig_astaro` | Aura #FFC040 Halo/Rivet +Star | 시간 가속 | 모든 스킬의 재사용 대기가 25% 줄고 행동이 10% 빨라집니다. | 아스타로 (엘프 마법사) — 흐르는 시간을 조금 앞당깁니다. |
| `passive_sig_aura` | Bow #FFC040 Halo/Rivet +Star | 바람의 사수 | 스킬 재사용 대기가 30% 줄고 행동이 15% 빨라집니다. | 아우라 (엘프 길잡이) — 바람을 타고 쏘는 화살은 멈추지 않습니다. |
| `passive_sig_bahar` | Fist #FFC040 Halo/Rivet +Star | 왕의 위엄 | 3칸 안의 적이 수시로 공포에 떱니다. | 바하르 (수인 투사) — 그가 포효하면 짐승도 사람도 몸을 낮춥니다. |
| `passive_sig_baron` | Shield #FFC040 Halo/Rivet +Star | 불굴 | 한 층에 한 번, 쓰러질 피해를 HP 1로 버팁니다. 근접 피격 피해의 20%를 되돌려주고, 부상이 40% 느리게 쌓입니다. | 바론 (수호자) — 쓰러지지 않는 벽. 돌 같은 피부를 타고났습니다. |
| `passive_sig_batel` | Bow #80A8FF Radial/Double +Star | 발파 | 거는 상태 이상이 한 단계 강해지고 화염 저항이 30% 오릅니다. | 바텔 (드워프 길잡이) — 폭약 냄새가 몸에 배었습니다. |
| `passive_sig_belian` | Aura #FFC040 Halo/Rivet +Star | 죽음의 수확 | 적을 쓰러뜨리면 최대 MP의 12%를 회복하고 영혼 드롭 확률이 15% 오릅니다. | 벨리안 (인간 마법사) — 죽음에서 마력을 거둡니다. |
| `passive_sig_bella` | Flame #80A8FF Radial/Double +Star | 불꽃 혈통 | MP를 쓰는 스킬의 효과가 15% 오르고, 공격에 화염 피해가 더해집니다. | 벨라 (마법사) — 강한 마력을 거칠게 씁니다. 몸이 약합니다. |
| `passive_sig_bor` | Fist #C8C8D0 Plate/Notch +Up | 투지 | 최대 스태미나가 20 오릅니다. | 보르 (수인 투사) — 지치지 않고 싸웁니다. |
| `passive_sig_bran` | Eye #80A8FF Radial/Double +Star | 저격 | 명중이 5%, 치명타 피해가 30% 오릅니다. | 브란 (인간 궁수) — 한 발이면 충분합니다. |
| `passive_sig_brunhild` | Shield #80A8FF Radial/Double +Star | 방패벽 | 방어력이 6, 넉백 저항이 30% 오릅니다. | 브룬힐트 (드워프 수호자) — 동료 앞에 서면 벽이 됩니다. |
| `passive_sig_camilla` | Sword #80A8FF Radial/Double +Star | 쌍검 | 공격이 18% 확률로 두 번 들어가지만 방어력이 3 낮습니다. | 카밀라 (인간 검사) — 두 자루 검으로 쉴 새 없이 벱니다. 방어는 허술합니다. |
| `passive_sig_cob` | Bow #80A8FF Radial/Double +Star | 도둑의 눈 | 숨은 보물 상자를 찾아내고 장비 드롭 확률이 15% 오릅니다. | 코브 (인간 길잡이) — 주머니와 상자라면 뭐든 엽니다. |
| `passive_sig_crow` | Bow #FFC040 Halo/Rivet +Star | 그림자 | 치명타 확률 15%, 치명타 피해 40%가 오르고 적의 시선을 덜 받습니다. | 크로우 (인간 길잡이) — 보이지 않는 곳에서 목을 노립니다. |
| `passive_sig_dale` | Bow #80A8FF Radial/Double +Star | 사냥꾼의 눈 | 명중이 5% 오릅니다. | 데일 (인간 궁수) — 짐승을 쫓던 활솜씨로 먹고삽니다. |
| `passive_sig_doyun` | Shield #80A8FF Radial/Double +Star | 수호 서약 | 부상이 쌓이는 속도가 30% 느리고, 넉백 저항이 40% 오릅니다. | 도윤 (수호자) — 동료를 가리고 북돋습니다. 공격은 약합니다. |
| `passive_sig_edgar` | Shield #C8C8D0 Plate/Notch +Up | 노병 | 공포 저항이 30% 오르지만 이동이 10% 느립니다. | 에드가 (인간 수호자) — 몸은 굼떠도 마음은 흔들리지 않습니다. |
| `passive_sig_elena` | Crown #FFC040 Halo/Rivet +Star | 성녀의 가호 | 한 층에 한 번, 쓰러질 피해를 HP 1로 버팁니다. MP를 쓰는 스킬의 효과가 25% 오르고, 부상이 30% 느리게 쌓입니다. | 엘레나 (성직자) — 기적을 부르는 신앙. 성스러운 손길을 씁니다. |
| `passive_sig_ember` | Flame #80A8FF Radial/Double +Star | 불씨 | 화염 피해가 20% 오릅니다. | 엠버 (엘프 소환사) — 불의 정령을 강아지처럼 부립니다. |
| `passive_sig_ethan` | Boot #FFC040 Halo/Rivet +Star | 전설의 발걸음 | 숨은 보물 상자를 찾아내고, 장비 드롭 확률이 20%, 영혼 드롭 확률이 15% 오릅니다. | 에단 (길잡이) — 지치지 않는 발걸음. 어떤 길도 두렵지 않습니다. |
| `passive_sig_eve` | Cross #80A8FF Radial/Double +Star | 순교 | 최대 HP가 20 오르고 치유 스킬이 부상을 하나 더 치료합니다. | 이브 (인간 성직자) — 제 몸을 내어 동료를 살립니다. |
| `passive_sig_fenri` | Fist #80A8FF Radial/Double +Star | 늑대 피 | 적을 쓰러뜨리면 스태미나 15%를 회복하고 이동 속도가 10% 오릅니다. | 펜리 (수인 투사) — 피 냄새를 맡으면 달립니다. |
| `passive_sig_finn` | Bow #C8C8D0 Plate/Notch +Up | 지도 그리기 | 시야가 넓어집니다. | 핀 (인간 길잡이) — 한 번 본 길은 잊지 않습니다. |
| `passive_sig_gabriel` | Cross #80A8FF Radial/Double +Star | 퇴마 | 언데드에게 주는 피해가 40% 늘어납니다. | 가브리엘 (인간 성직자) — 망자를 돌려보내는 법을 압니다. |
| `passive_sig_gail` | Sword #FFC040 Halo/Rivet +Star | 불사 | 한 층에 한 번 쓰러질 피해를 버티고, 그 뒤 10초간 광폭해집니다(행동 속도·흡혈↑). | 가일 (인간 검사) — 죽음의 문턱에서 돌아올 때마다 더 강해집니다. |
| `passive_sig_gar` | Fist #FFC040 Halo/Rivet +Star | 피의 군주 | 준 피해의 8%를 흡혈하고 적을 쓰러뜨릴 때마다 스태미나 20%를 회복합니다. | 가르 (수인 투사) — 피를 마실수록 멈추지 않습니다. |
| `passive_sig_gareth` | Sword #C8C8D0 Plate/Notch +Up | 늦깎이 | 경험치를 15% 더 얻습니다. | 가렛 (인간 검사) — 뒤늦게 검을 잡았지만 누구보다 빨리 배웁니다. |
| `passive_sig_gor` | Shield #FFC040 Halo/Rivet +Star | 산의 심장 | 석화에 걸리지 않고, 다운 저항·넉백 저항이 최대가 됩니다. | 고르 (드워프 수호자) — 산이 무너지지 않듯 쓰러지지 않습니다. |
| `passive_sig_gordon` | Shield #C8C8D0 Plate/Notch +Up | 버티기 | 넉백 저항이 40%, 다운 저항이 20% 오릅니다. | 고든 (드워프 수호자) — 한 걸음도 물러서지 않습니다. |
| `passive_sig_greta` | Shield #80A8FF Radial/Double +Star | 가시 | 근접 피격 피해의 25%를 되돌려줍니다. | 그레타 (인간 수호자) — 때리는 쪽이 더 아픕니다. |
| `passive_sig_grom` | Fist #C8C8D0 Plate/Notch +Up | 대식가 | 가방 포션의 회복량이 40% 늘어납니다. | 그롬 (수인 투사) — 먹는 만큼 힘이 납니다. |
| `passive_sig_haku` | Fist #80A8FF Radial/Double +Star | 권법 | 공격이 12% 확률로 두 번 들어가고 행동이 8% 빨라집니다. | 하쿠 (수인 투사) — 연타 끝에 결정타를 꽂습니다. |
| `passive_sig_hanna` | Shield #C8C8D0 Plate/Notch +Up | 막기 연습 | 패턴 비용이 10% 줄어듭니다. | 한나 (인간 수호자) — 막는 법부터 배웠습니다. |
| `passive_sig_hargen` | Sword #80A8FF Radial/Double +Star | 파쇄 | 대상 방어력의 25%를 무시합니다. | 하르겐 (드워프 검사) — 갑옷째 쪼갭니다. |
| `passive_sig_harin` | Cross #C8C8D0 Plate/Notch +Up | 성가 | 최대 MP가 15 오릅니다. | 하린 (인간 성직자) — 노래하듯 기도합니다. |
| `passive_sig_hawk` | Eye #80A8FF Radial/Double +Star | 매의 눈 | 명중이 10% 오르고 엘리트와 보스에게 20% 더 강합니다. | 호크 (인간 궁수) — 하늘 높이서 먹이를 고르듯 적을 고릅니다. |
| `passive_sig_ian` | Sword #80A8FF Radial/Double +Star | 바람걸음 | 이동 속도가 15%, 회피가 5% 오릅니다. | 이안 (엘프 검사) — 바람처럼 치고 빠집니다. |
| `passive_sig_isolde` | Aura #FFC040 Halo/Rivet +Star | 마력의 원천 | MP를 쓰는 스킬의 효과가 30% 오르고, 스킬이 25% 확률로 MP·스태미나를 쓰지 않습니다. | 이솔데 (마법사) — 타고난 마력. 마력탄과 냉기를 자유롭게 다룹니다. |
| `passive_sig_jesse` | Bow #C8C8D0 Plate/Notch +Up | 덫 감각 | 숨은 문을 찾아냅니다. | 제시 (인간 길잡이) — 숨긴 것은 보이면 끝입니다. |
| `passive_sig_jude` | Sword #C8C8D0 Plate/Notch +Up | 한 판 승부 | 치명타 확률이 8% 오르고 명중이 5% 낮아집니다. | 쥬드 (인간 검사) — 크게 걸고 크게 잃습니다. |
| `passive_sig_kael` | Spiral #80A8FF Radial/Double +Star | 무리의 주인 | 최대 MP가 20 오르고 MP 회복 속도가 30% 빨라집니다. | 카엘 (인간 소환사) — 바람의 늑대들이 그의 곁을 떠나지 않습니다. |
| `passive_sig_kin` | Fist #FFC040 Halo/Rivet +Star | 폭풍 | 행동이 25% 빨라지고 공격이 15% 확률로 두 번 들어갑니다. | 킨 (수인 투사) — 눈으로 따라갈 수 없는 연타. |
| `passive_sig_leon` | Sword #FFC040 Halo/Rivet +Star | 검성의 경지 | 공격이 20% 확률로 두 번 들어가고, 대상 방어력의 20%를 무시하며, 명중이 8% 오릅니다. | 레온 (검사) — 빠르고 정확한 연격, 흔들림 없는 마음. 타고난 검재입니다. |
| `passive_sig_luciel` | Cross #FFC040 Halo/Rivet +Star | 대주교 | 스킬 재사용 대기가 30% 줄고 MP를 쓰는 스킬의 효과가 20% 오릅니다. | 루시엘 (인간 성직자) — 그의 기도 앞에 죽음도 물러섭니다. |
| `passive_sig_lucy` | Aura #C8C8D0 Plate/Notch +Up | 넘치는 마력 | 최대 MP가 20 오르고 최대 HP가 10 줄어듭니다. | 루시 (인간 마법사) — 몸은 약해도 마력은 넘칩니다. |
| `passive_sig_lumen` | Shield #80A8FF Radial/Double +Star | 결계 | 마법 저항이 20%, 마법 반사가 15% 오릅니다. | 루멘 (엘프 수호자) — 마법을 막는 결계를 두릅니다. |
| `passive_sig_lumi` | Aura #80A8FF Radial/Double +Star | 정령 친구 | 최대 MP가 10 오릅니다. | 루미 (엘프 소환사) — 어릴 적부터 정령과 놀았습니다. |
| `passive_sig_lyra` | Bow #80A8FF Radial/Double +Star | 속사 | 행동이 10% 빨라집니다. | 리라 (엘프 궁수) — 시위를 당기는 손이 보이지 않습니다. |
| `passive_sig_magda` | Cross #80A8FF Radial/Double +Star | 해독 | 독에 걸리지 않고 스킬 재사용 대기가 15% 줄어듭니다. | 마그다 (인간 성직자) — 독은 모두 그녀의 손에서 풀립니다. |
| `passive_sig_marta` | Sword #C8C8D0 Plate/Notch +Up | 손질된 장비 | 방어력이 3, 내구도가 2 오릅니다. | 마르타 (인간 검사) — 손질이 잘된 장비를 아낍니다. |
| `passive_sig_mei` | Bow #C8C8D0 Plate/Notch +Up | 밝은 눈 | 숨은 보물 상자를 찾아내고 명중이 5% 오릅니다. | 메이 (엘프 길잡이) — 먼 곳의 반짝임을 봅니다. |
| `passive_sig_mina` | Eye #80A8FF Radial/Double +Star | 한가운데 | 치명타 확률이 5% 오릅니다. | 미나 (인간 궁수) — 과녁 한가운데만 봅니다. |
| `passive_sig_mira` | Drop #80A8FF Radial/Double +Star | 피의 갈증 | 준 피해의 5%를 HP로 회복하고, 적을 쓰러뜨리면 스태미나를 10% 회복합니다. | 미라 (투사) — 피를 볼수록 강해집니다. 물러설 줄을 모릅니다. |
| `passive_sig_morgan` | Aura #80A8FF Radial/Double +Star | 깊은 저주 | 거는 상태 이상이 한 단계 강해지고 MP를 쓰는 스킬의 효과가 10% 오릅니다. | 모르간 (인간 마법사) — 저주가 뼛속까지 스며듭니다. |
| `passive_sig_nate` | Aura #C8C8D0 Plate/Notch +Up | 독서가 | 서고에서 스킬북을 쓸 때 30% 확률로 책이 남습니다. | 네이트 (인간 마법사) — 책이라면 금세 읽어 냅니다. |
| `passive_sig_nerea` | Drop #80A8FF Radial/Double +Star | 서리 계약 | MP를 쓰는 스킬의 효과가 10% 오르고 마법 저항이 10% 오릅니다. | 네레아 (엘프 소환사) — 얼음 정령과 맺은 약속을 지킵니다. |
| `passive_sig_nile` | Bow #80A8FF Radial/Double +Star | 척후 | 시야가 넓어지고 명중이 8% 오릅니다. | 나일 (인간 길잡이) — 적보다 먼저 보고 먼저 쏩니다. |
| `passive_sig_noel` | Cross #80A8FF Radial/Double +Star | 긴 축복 | 동료에게 거는 강화의 지속 시간이 50% 늘어납니다. | 노엘 (엘프 성직자) — 축복이 오래 머뭅니다. |
| `passive_sig_nova` | Aura #FFC040 Halo/Rivet +Star | 별빛 | 최대 MP가 30, MP를 쓰는 스킬의 효과가 20% 오릅니다. | 노바 (엘프 마법사) — 하늘의 마력을 끌어옵니다. |
| `passive_sig_nua` | Fist #80A8FF Radial/Double +Star | 독손톱 | 공격에 독이 더해지고 거는 상태 이상이 한 단계 강해집니다. | 누아 (엘프 투사) — 손톱에 독을 바릅니다. |
| `passive_sig_odo` | Drop #80A8FF Radial/Double +Star | 끈기 | MP 재생이 0.1 오릅니다. | 오도 (인간 소환사) — 주문을 외울 때 혀가 꼬입니다. 대신 끈기는 있습니다. |
| `passive_sig_olaf` | Shield #80A8FF Radial/Double +Star | 돌파 | 넉백 저항·스턴 내성이 30% 오르고 패턴 비용이 10% 줄어듭니다. | 올라프 (드워프 수호자) — 방패째 들이받아 쓰러뜨립니다. |
| `passive_sig_olga` | Bow #C8C8D0 Plate/Notch +Up | 금맥 | 몬스터 금화가 20% 늘어납니다 (파티에서 가장 높은 것만). | 올가 (드워프 길잡이) — 금 냄새를 맡습니다. |
| `passive_sig_oscar` | Aura #C8C8D0 Plate/Notch +Up | 고요한 숨 | MP 재생이 0.15 오릅니다. | 오스카 (인간 마법사) — 숨을 고르면 마력이 차오릅니다. |
| `passive_sig_owen` | Sword #C8C8D0 Plate/Notch +Up | 살고 싶다 | 회피가 8% 오르지만 공포 저항이 20% 낮습니다. | 오웬 (인간 검사) — 무섭지만 피하는 법만큼은 빨리 익혔습니다. |
| `passive_sig_philip` | Cross #C8C8D0 Plate/Notch +Up | 깊은 기도 | MP를 쓰는 스킬의 효과가 10% 오릅니다. | 필립 (인간 성직자) — 기도가 조금씩 깊어집니다. |
| `passive_sig_pip` | Boot #80A8FF Radial/Double +Star | 숲의 발걸음 | 이동 속도가 8% 오릅니다. | 핍 (엘프 궁수) — 나무 사이를 소리 없이 걷습니다. |
| `passive_sig_pipi` | Aura #C8C8D0 Plate/Notch +Up | 불장난 | 불 계열 스킬의 효과가 25% 오릅니다. | 피피 (엘프 마법사) — 불이라면 뭐든 좋아합니다. |
| `passive_sig_ragna` | Fist #FFC040 Halo/Rivet +Star | 포식자 | 준 피해의 6%를 HP로, 적을 쓰러뜨리면 스태미나 15%를 회복하고, HP 35% 미만 적에게 근접 피해가 35% 늘어납니다. | 라그나 (투사) — 타고난 포식자. 연타를 마무리할 줄 압니다. |
| `passive_sig_reina` | Bow #80A8FF Radial/Double +Star | 급소 사격 | 치명타 확률이 10%, 치명타 피해가 25% 오릅니다. | 레이나 (엘프 길잡이) — 화살 한 대로 끝냅니다. |
| `passive_sig_rin` | Bow #80A8FF Radial/Double +Star | 매의 눈 | 대상 방어력의 15%를 무시하고, 명중이 5% 오릅니다. | 린 (길잡이) — 활도 쏠 줄 아는 길잡이. 운은 조금 덜합니다. |
| `passive_sig_rohan` | Sword #80A8FF Radial/Double +Star | 노련한 지휘 | 위협이 50%, 공포 저항이 30% 오릅니다. | 로한 (인간 검사) — 전장을 아는 목소리가 동료를 움직입니다. |
| `passive_sig_rosa` | Cross #80A8FF Radial/Double +Star | 자애의 손 | 스킬이 15% 확률로 MP·스태미나를 쓰지 않고, MP를 쓰는 스킬의 효과가 10% 오릅니다. | 로사 (성직자) — 치유에 전념합니다. 싸움은 멀리합니다. |
| `passive_sig_ruru` | Fist #C8C8D0 Plate/Notch +Up | 날쌘 발 | 이동 속도가 15% 오릅니다. | 루루 (수인 투사) — 누구보다 먼저 닿습니다. |
| `passive_sig_sebastian` | Shield #80A8FF Radial/Double +Star | 기사도 | 부상이 30% 느리게 쌓이고 위협이 50% 오릅니다. | 세바스찬 (인간 수호자) — 맹세한 대로 맨 앞에 섭니다. |
| `passive_sig_seira` | Sword #80A8FF Radial/Double +Star | 결투 | 4칸 안에 적이 하나뿐이면 공격력이 30% 오릅니다. | 세이라 (인간 검사) — 일대일이라면 누구에게도 지지 않습니다. |
| `passive_sig_seraphin` | Cross #80A8FF Radial/Double +Star | 전투 기도 | 4칸 안의 동료 HP 재생이 1.5 오르고 준 피해의 5%를 흡혈합니다. | 세라핀 (인간 성직자) — 철퇴로 때리고 기도로 감쌉니다. |
| `passive_sig_serin` | Sword #80A8FF Radial/Double +Star | 칼춤 | 공격이 15% 확률로 두 번 들어갑니다. | 세린 (검사) — 구르며 베는 기교파. 날렵하지만 힘은 조금 약합니다. |
| `passive_sig_sian` | Bow #FFC040 Halo/Rivet +Star | 숲의 눈 | 숨은 문과 보물을 찾아내고 공격에 독이 더해집니다. | 시안 (엘프 길잡이) — 숲의 모든 길과 숨은 방을 압니다. |
| `passive_sig_skip` | Bow #C8C8D0 Plate/Notch +Up | 가벼운 발 | 지친 걸음이 30% 덜 느려집니다. | 스킵 (인간 길잡이) — 하루 종일 걸어도 멀쩡합니다. |
| `passive_sig_sora` | Spiral #80A8FF Radial/Double +Star | 바람의 귀 | 이동 속도가 5% 오르고 최대 MP가 5 오릅니다. | 소라 (인간 소환사) — 바람이 하는 말을 알아듣습니다. |
| `passive_sig_sui` | Cross #C8C8D0 Plate/Notch +Up | 숲의 숨결 | 4칸 안의 동료(자신 포함) HP 재생이 1 오릅니다. | 수이 (엘프 성직자) — 곁에 있으면 상처가 아뭅니다. |
| `passive_sig_sylvaine` | Star #80A8FF Radial/Double +Star | 월시 | 치명타 확률이 10%, 치명타 피해가 25% 오릅니다. | 실베인 (엘프 궁수) — 달빛 아래 쏜 화살은 빗나가지 않습니다. |
| `passive_sig_sylvia` | Aura #80A8FF Radial/Double +Star | 환영 | 회피가 15% 오릅니다. | 실비아 (엘프 마법사) — 어디에 있는지 알 수 없습니다. |
| `passive_sig_theron` | Aura #80A8FF Radial/Double +Star | 검과 주문 | 지팡이가 아닌 무기를 들어도 마법 효과가 40% 덜 줄어듭니다. | 테론 (인간 마법사) — 검을 쥐고도 주문을 욉니다. |
| `passive_sig_toby` | Shield #C8C8D0 Plate/Notch +Up | 짐꾼 | 가방 포션의 회복량이 25% 늘고, 최대 스태미나가 10 오릅니다. | 토비 (인간 수호자) — 짐을 잔뜩 지고도 지치지 않습니다. |
| `passive_sig_volk` | Sword #80A8FF Radial/Double +Star | 피의 광기 | HP가 낮을수록 피해가 최대 40%까지 늘어납니다. | 볼크 (인간 검사) — 벨수록 미쳐 갑니다. |
| `passive_sig_yak` | Fist #C8C8D0 Plate/Notch +Up | 무쇠 주먹 | 타격력이 3 오릅니다. | 야크 (드워프 투사) — 주먹이 곧 무기입니다. |
| `passive_sig_yuna` | Coin #80A8FF Radial/Double +Star | 보물 코 | 몬스터 금화가 25%, 장비 드롭 확률이 20% 오릅니다 (파티에서 가장 높은 것만). | 유나 (길잡이) — 숨은 것을 귀신같이 찾습니다. 몸은 약합니다. |
| `passive_sig_zahara` | Aura #80A8FF Radial/Double +Star | 뇌운 | 연쇄 스킬이 한 번 더 튕기고 공격에 번개가 더해집니다. | 자하라 (인간 마법사) — 번개가 한 번 더 튕깁니다. |
| `passive_sig_zena` | Fist #80A8FF Radial/Double +Star | 검투장 | 3칸 안의 적 하나마다 공격력이 8% 오릅니다 (최대 5명). | 제나 (인간 투사) — 관중이 많을수록, 적이 많을수록 신이 납니다. |

## UI 기호 (45)

쓰는 곳 = 그 키를 부르는 코드 줄

| 파일 | 현재 | 이름 | 의미(원문) | 쓰는 곳 |
|---|---|---|---|---|
| `ui_antidote` | Potion #60D040 Radial/Round +Plus | antidote | 보급품: 해독제, 만능약<br>SoulGuildPerks.cs: `Perk(SoulPerk.AntidoteWard, SoulPerkGroup.Supplies, "해독 전문", "ui:antidote", new[] { "해독제·만능약: 상태이상 면역 +10초" },` |  |
| `ui_base` | Gear #A0A0B0 Plate/Cut | base | SoulMercenaryPopup.cs: `default: return SoulIconSet.Ui("base");`<br>SoulDescribe.cs: `return SoulIconSet.Ui("base");` |  |
| `ui_buff` | Star #70E070 Plate/Cut +Up | buff | SoulMercenaryPopup.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("buff"), $"쓸 때마다 한 번 더 겹칩니다 (최대 {pattern.MaxStacks}중첩) · 시간 갱신"));`<br>SoulMercenaryPopup.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("buff"), $"{pattern.ImbueDuration.Evaluate(stats):0.#}초 동안 공격에 묻어 나감"));` |  |
| `ui_camp` | Flame #F09030 Radial/Round | camp | 보급품: 야영 도구<br>SoulGuildPerks.cs: `Perk(SoulPerk.CampMastery, SoulPerkGroup.Expedition, "야영 숙련", "ui:camp", new[] { "야영 피로 회복 +25%", "야영 부상 회복 2단`<br>SoulGuildPerks.cs: `Perk(SoulPerk.AutoObjects, SoulPerkGroup.Expedition, "오브젝트 활용", "ui:camp", new[] { "던전 오브젝트 자동 사용" }, new[] { ` |  |
| `ui_close` | Cross #F05050 Burst/Round | close | SoulMapPopup.cs: `var close = SoulUi.Button(frame, SoulIconSet.Ui("close") == null ? "X" : "", SoulUi.Bad, () => Close(), 26, So`<br>SoulMapPopup.cs: `var close = SoulUi.Button(frame, SoulIconSet.Ui("close") == null ? "X" : "", SoulUi.Bad, () => Close(), 26, So` |  |
| `ui_cooldown` | Hourglass #90A0E0 Plate/Cut +Clock | cooldown | SoulGuildPerks.cs: `Perk(SoulPerk.TrainingTime, SoulPerkGroup.Training, "훈련 시간 단축", "ui:cooldown", new[] { "훈련 시간 −15%", "훈련 시간 −3`<br>SoulHudView.cs: `speedButton = SoulUi.Button(right, "×1", SoulUi.TabInactive, SoulExpeditionRunner.NextGameSpeed, 22, SoulIconS` |  |
| `ui_dot_hero` | Shield #60E060 Halo/Round | dot_hero | SoulMapPopup.cs: `Legend(header, SoulIconSet.Ui("dot_hero"), "용병");` |  |
| `ui_dot_monster` | Skull #E05050 Halo/Round | dot_monster | SoulMapPopup.cs: `Legend(header, SoulIconSet.Ui("dot_monster"), "몬스터");` |  |
| `ui_equipment` | Anvil #B0A080 Plate/Cut | equipment | SoulCampaignBoard.cs: `case SoulQuestBonus.Equipment: return SoulIconSet.Ui("equipment");`<br>SoulReportPanel.cs: `Stat(totals, SoulIconSet.Ui("equipment"), $"{report.Found.Count}", "전리품", Color.white);` |  |
| `ui_exit` | Banner #F0C040 Burst/Notch | exit | SoulGuildPerks.cs: `Perk(SoulPerk.CautiousRetreat, SoulPerkGroup.Expedition, "신중한 후퇴", "ui:exit", new[] { "위기 판정 HP 30%", "위기 판정 H`<br>SoulMapPopup.cs: `Legend(header, SoulIconSet.Ui("exit"), "출구");` |  |
| `ui_expand` | Gear #7090C0 Burst/Notch +Plus | expand | SoulHudView.cs: `var expand = SoulUi.Button(header, "", SoulUi.TabInactive, () => SoulMapPopup.Open(Controller, World), 18, Sou`<br>SoulMercenaryPopup.cs: `var more = SoulUi.Button(head, "상세 스탯", SoulUi.TabInactive, () => { details = true; signature = null; }, 20, S` |  |
| `ui_fold` | Pulse #7090C0 Burst/Notch +Minus | fold | SoulHudView.cs: `foldButton = SoulUi.Button(header, "", SoulUi.TabInactive, ToggleMinimap, 18, SoulIconSet.Ui("fold"));`<br>SoulMercenaryPopup.cs: `var back = SoulUi.Button(top, "돌아가기", SoulUi.TabInactive, () => { details = false; signature = null; }, 20, So` |  |
| `ui_follow` | Arrows #60D0D0 Burst/Notch | follow | SoulHudView.cs: `autoButton = SoulUi.Button(right, "자동 ON", SoulUi.TabActive, () => Session.AutoExplore = !Session.AutoExplore,`<br>SoulHudView.cs: `var follow = SoulUi.Button(header, "", SoulUi.TabInactive, () => World.Follow(), 18, SoulIconSet.Ui("follow"))` |  |
| `ui_gear` | Gear #B0B8D0 Plate/Notch | gear | SoulHudView.cs: `var settings = SoulUi.Button(right, "", SoulUi.TabInactive, () => PopupManager.Instance?.Open(PopupType.Settin`<br>SoulVillageView.cs: `var settings = SoulUi.Button(bar, "설정", SoulUi.TabInactive, () => PopupManager.Instance?.Open(PopupType.Settin` |  |
| `ui_gold` | Coin #F0C040 Burst/Notch | gold | SoulGuildPerks.cs: `Perk(SoulPerk.CarryKinds, SoulPerkGroup.Expedition, "준비물 칸", "ui:gold", new[] { "준비물 종류 +1", "준비물 종류 +2" }, ne`<br>SoulGuildPerks.cs: `Perk(SoulPerk.ShopDiscount, SoulPerkGroup.Supplies, "상점 할인", "ui:gold", new[] { "소모품 −5%", "소모품 −10%", "소모품 −1` |  |
| `ui_height` | Arrows #A0C0F0 Plate/Cut +Up | height | SoulMercenaryPopup.cs: `if (!Mathf.Approximately(soul.HeightMultiplier, 1)) lines.Add(new SoulLine(SoulIconSet.Ui("height"), $"키 ×{sou` |  |
| `ui_kills` | Skull #E06060 Plate/Cut | kills | SoulMemorialPopup.cs: `SoulTooltip.Attach(plate, SoulIconSet.Ui("kills"), record.Name, () => RecordLines(shown));`<br>SoulMemorialPopup.cs: `new SoulLine(SoulIconSet.Ui("kills"), $"처치 {record.Kills}"),` |  |
| `ui_knockback` | Fist #C0C0C0 Plate/Cut +Bolt | knockback | SoulMercenaryPopup.cs: `if (pattern.Knockback > 0) lines.Add(new SoulLine(SoulIconSet.Ui("knockback"), $"넉백 {pattern.Knockback:0.#}칸 (`<br>SoulDescribe.cs: `if (skill.Knockback > 0) lines.Add(new SoulLine(SoulIconSet.Ui("knockback"), $"넉백 {skill.Knockback:0.#}칸 (대상 몸` |  |
| `ui_leader` | Crown #F0C040 Halo/Round | leader | SoulHudView.cs: `card.Crown = SoulUi.Icon(rect, SoulIconSet.Ui("leader"), 34, "Leader");`<br>SoulMercenaryPopup.cs: `leaderButton = SoulUi.Button(info, "리더 지정", SoulUi.TabInactive, () => { Session.SetLeader(Hero); signature = n` |  |
| `ui_leap` | Boot #F0A040 Plate/Cut +Up | leap | SoulMercenaryPopup.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("leap"), $"{pattern.Range:0.#}칸 안의 대상 등 뒤로 순간이동해 공격 · 배후 피해 ×{pattern.Ba`<br>SoulDescribe.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("leap"), "대상 바로 옆으로 도약합니다."));` |  |
| `ui_level` | Star #F0C040 Burst/Notch +Up | level | SoulGuildPerks.cs: `Perk(SoulPerk.TrainingCap, SoulPerkGroup.Training, "훈련 한계", "ui:level", new[] { "훈련마다 10회까지", "훈련마다 15회까지", "훈`<br>SoulReportPanel.cs: `Stat(totals, SoulIconSet.Ui("level"), $"+{levels}", "레벨업", SoulUi.Good);` |  |
| `ui_lock` | Chain #707080 Plate/Cut | lock | SoulGuildPopup.cs: `if (block != null && level < def.MaxLevel) lines.Add(new SoulLine(SoulIconSet.Ui("lock"), block));`<br>SoulMercenaryPopup.cs: `new SoulLine(SoulIconSet.Ui("lock"), $"패턴 실패 확률 {SoulCombat.WoundFailChance(hero) * 100:0}% ({SoulCombat.Wound` |  |
| `ui_look` | Eye #C080F0 Plate/Cut | look | SoulMercenaryPopup.cs: `if (!string.IsNullOrEmpty(soul.Appearance.Body) // !string.IsNullOrEmpty(soul.Appearance.Head)) lines.Add(new `<br>SoulBuildingPopup.cs: `: slot == SoulEquipSlot.Head ? SoulIconSet.Ui("look") : SoulIconSet.Ui("gold");` |  |
| `ui_map` | Eye #4090D0 Burst/Notch | map | SoulGuildPerks.cs: `Perk(SoulPerk.ExitMap, SoulPerkGroup.Expedition, "출구 지도", "ui:map", new[] { "포탈 위치 표시" }, new[] { 1500 }, new[`<br>SoulMapPopup.cs: `SoulUi.Icon(header, SoulIconSet.Ui("map"), 48);` |  |
| `ui_party` | Banner #60B0F0 Burst/Notch | party | SoulGuildPerks.cs: `Perk(SoulPerk.PartySize, SoulPerkGroup.Expedition, "파티 정원", "ui:party", new[] { "파티 4명", "파티 5명" }, new[] { 80`<br>SoulGuildPerks.cs: `Perk(SoulPerk.PartyCount, SoulPerkGroup.Expedition, "파티 편성", "ui:party", new[] { "파티 2개", "파티 3개", "파티 4개", "파` |  |
| `ui_passive` | Aura #80C0A0 Plate/Cut | passive | SoulMercenaryPopup.cs: `IconTile(passiveGrid, hero, "Ability", passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), passiv`<br>SoulMercenaryPopup.cs: `if (passive != null) lines.Add(new SoulLine(passive.Icon != null ? passive.Icon : SoulIconSet.Ui("passive"), $` |  |
| `ui_pierce` | Arrows #F0D060 Plate/Cut +Up | pierce | SoulMercenaryPopup.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("pierce"), $"방어 관통 {SoulDescribe.Formula(pattern.Pierce, rules, stats)}"` |  |
| `ui_potion` | Potion #E04848 Radial/Round | potion | 보급품: 회복 포션, 상급 회복 포션<br>SoulGuildPerks.cs: `Perk(SoulPerk.PotionPower, SoulPerkGroup.Supplies, "물약 효율", "ui:potion", new[] { "회복량 +10%", "회복량 +20%", "회복량 `<br>SoulBuildingPopupSheet.cs: `var use = SoulKit.Action(wounds, $"포션 ({Campaign.Potions})", SoulUi.TabInactive, true, () => Campaign.UsePotio` |  |
| `ui_potion_mana` | Potion #4080F0 Radial/Round | potion_mana | 보급품: 마나 물약 |  |
| `ui_potion_stamina` | Potion #F0C040 Radial/Round | potion_stamina | 보급품: 스태미나 물약 |  |
| `ui_preserve` | Chain #70C0F0 Burst/Notch | preserve | 보급품: 영혼석<br>SoulCampaignBoard.cs: `case SoulQuestBonus.SoulStone: return SoulIconSet.Ui("preserve");`<br>SoulGuildPerks.cs: `Perk(SoulPerk.SoulStones, SoulPerkGroup.Expedition, "영혼석 주머니", "ui:preserve", new[] { "출정 때 영혼석 +1", "출정 때 영혼석` |  |
| `ui_race` | Horn #C0A060 Plate/Cut | race | SoulMemorialPopup.cs: `var face = SoulUi.Portrait(card, sprite, 118, SoulIconSet.Ui("race"), 2.4f, .34f);`<br>SoulMemorialPopup.cs: `new SoulLine(SoulIconSet.Ui("race"), $"{record.Race} {record.Job} · Lv.{record.Level} · {record.Grade}등급"),` |  |
| `ui_range` | Arrows #E0E0E0 Plate/Cut | range | SoulMercenaryPopup.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("range"), $"사거리 {pattern.Range:0.#}칸"));`<br>SoulMercenaryPopup.cs: `if (pattern.AreaRadius > 0) lines.Add(new SoulLine(SoulIconSet.Ui("range"), $"주변 {pattern.AreaRadius:0.#}칸 안의 ` |  |
| `ui_scroll_breath` | Bolt #F0C040 Plate/Double +Plus | scroll_breath | 보급품: 숨결의 두루마리 |  |
| `ui_scroll_fury` | Sword #F06040 Plate/Double +Up | scroll_fury | 보급품: 투지의 두루마리 |  |
| `ui_scroll_gale` | Boot #80D0F0 Plate/Double +Up | scroll_gale | 보급품: 질풍의 두루마리 |  |
| `ui_scroll_guard` | Shield #6090E0 Plate/Double +Up | scroll_guard | 보급품: 수호의 두루마리 |  |
| `ui_scroll_heal` | Cross #70E090 Plate/Double | scroll_heal | 보급품: 치유의 두루마리, 봉합의 두루마리<br>SoulGuildPerks.cs: `Perk(SoulPerk.ScrollScribe, SoulPerkGroup.Supplies, "두루마리 필사", "ui:scroll_heal", new[] { "두루마리 지속 +20%", "두루마리` |  |
| `ui_scroll_purify` | Aura #E0E0FF Plate/Double | scroll_purify | 보급품: 정화의 두루마리 |  |
| `ui_scroll_return` | Banner #F0C040 Burst/Double +Star | scroll_return | 보급품: 귀환의 두루마리<br>SoulGuildPerks.cs: `Perk(SoulPerk.ReturnScrollShop, SoulPerkGroup.Expedition, "귀환 두루마리 조달", "ui:scroll_return", new[] { "상점 판매 · 1` |  |
| `ui_skill` | Bolt #F0A040 Plate/Cut | skill | SoulCampaignBoard.cs: `case SoulQuestBonus.SkillBook: { var book = FindAsset(Data.AllSkills, quest.BonusId); return book != null && b`<br>SoulGuildPerks.cs: `Perk(SoulPerk.FocusedTraining, SoulPerkGroup.Training, "집중 훈련", "ui:skill", new[] { "15% 확률로 두 배", "30% 확률로 두 ` |  |
| `ui_soul` | Aura #B070FF Burst/Notch | soul | SoulCampaignBoard.cs: `case SoulQuestBonus.Soul: return SoulIconSet.Ui("soul");`<br>SoulAltarPopup.cs: `if (i >= hero.Souls.Count) { EmptySeat(slots, SoulIconSet.Ui("soul")); continue; }` |  |
| `ui_trigger` | Bolt #F0E060 Plate/Cut +Clock | trigger | SoulMercenaryPopup.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("trigger"), $"{when} 사용 · 대상: {who}"));`<br>SoulDescribe.cs: `lines.Add(new SoulLine(SoulIconSet.Ui("trigger"), SkillTriggerText(unit, skill)));` |  |
| `ui_unfold` | Pulse #7090C0 Burst/Notch +Plus | unfold | (코드에서 이름을 조립해 쓴다) |  |
| `ui_vault` | Crown #C080FF Burst/Notch | vault | SoulHudView.cs: `vault = Stat(right, SoulIconSet.Ui("vault"), "보관한 영혼");` |  |
