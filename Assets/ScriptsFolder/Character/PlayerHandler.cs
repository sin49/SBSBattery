using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;



public class PlayerHandler : MonoBehaviour
{
    public GameObject playerblackcircle;
    public GameObject Light2D;
    public bool ladderCheck;
    public bool ladderInteract;
    public event Action PlayerDeathEvent;
    public event Action changedimentiosnsfxEvent;
    public void registerchangedimentiosnsfxEvent(Action a)
    {
        changedimentiosnsfxEvent += a;
    }
    public bool isDie;
    public void InvokePlayerDeathEvent()
    {

        PlayerDeathEvent?.Invoke();
        PlayerDeathEvent = null;
    }
    float Skill1InputTimer;
    float Skill1InputCheck = 0.5f;

    public GameObject Fog;


    public bool formChange;
    #region 플레이어 변신관련 스탯
    public float CurrentPower;
    public float MaxPower = 60;
    public bool OnDeformField;
    public TransformType retoretype = TransformType.Default;
    public TransformPlace LastTransformPlace;
    bool jumprestrict;
    public IngameUIManager ingameUIManger;
    public void playerjumprestirct()
    {
        jumprestrict = true;
        CurrentPlayer.jumpBufferTimer = 0;
    }
    public void playerjumpaccept()
    {
        jumprestrict = false;
    }
    public Camera CurrentCamera;
    #endregion
    InteractiveObject interactobject;
   public RemoteObject remoteobject;
    float InteractTimer;
    [Header("항시 무적")]
    [Tooltip("무적 on/off기능")] public bool AlwaysInvincible;
    [Tooltip("이거 체크해야 위에 것 가능")] public bool alwaysFuncActive;
    public void GetInteratObject(InteractiveObject i)
    {
        if (i.CanInteract)
            interactobject = i;
    }

    public void InitInteratObject(InteractiveObject i)
    {
        if (interactobject != null && i == interactobject)
            interactobject = null;
    }
    public InteractiveObject ReturnInteractObject()
    {
        return interactobject;
    }
    public bool calculateInteractobjectNRemoteObjectDistance()
    {
        if (interactobject != null && remoteobject != null)
        {
            float disinteract;
            float DisRemote;
            disinteract = (interactobject.transform.position - CurrentPlayer.transform.position).magnitude;
            DisRemote = (remoteobject.transform.position - CurrentPlayer.transform.position).magnitude;
            if (disinteract < DisRemote)
                return true;
            else
                return false;
        
        }
        else if (interactobject == null && remoteobject != null)
        {
            return false;
        }
        else
        {
            return true;//true=interactobject;
        }
    }
    #region 플레이어 현재 위치,상태

    GameObject Playerprefab;

    public Player CurrentPlayer;// 행동 작업
    public void registerPlayer(GameObject o)//?
    {
        Playerprefab = o;
        CurrentPlayer = o.GetComponent<Player>();
    }
    public PlayerStat pStat; //스탯 분배 (스페셜어택)
    public direction lastDirection = direction.Right;
    #endregion
    public event Action transformevent;
    public event Action interactevent;
    public event Action keyinputevent;
    //변신
    public void registertransformevent(Action a)
    {
        transformevent += a;
    }
    //상호작용
    public void registerinteractevent(Action a)
    {
        interactevent += a;
    }

    public void registerkeyinputevent(Action a)
    {
        keyinputevent += a;
    }
    #region 싱글톤
    public static PlayerHandler instance;
    #endregion
    private void Awake()
    {
        #region 싱글톤
        if (instance == null)
        {
            instance = this;
        }
        Debug.Log("PlayerHandlerAwake");
        #endregion
        PlayerFormList p;
        if (TryGetComponent<PlayerFormList>(out p))
        {
            PlayerTransformList = p.playerformlist.Select((Value, index) => (Value, index))
                .ToDictionary(item => (TransformType)item.index, item => item.Value);
        }
        #region 캐릭터 초기화

        //CreateModelByCurrentType();
        #endregion

    }
    [Header("플레이어 낙사 높이?")]
    public float characterFallLimit;
    float CalculateCharacterFallLimit;
    public bool CharacterAutoFallEvent;
    event Action PlayerFallEvent;
    public void registerPlayerFallEvent(Action action)
    {
        PlayerFallEvent += action;
    }
    bool playerfallong;
    public void PlayerFallEventInvoke()
    {
        playerfallong = true;
        if (PlayerStat.instance.hp > 1)
            GameManager.instance.LoadingEffectToAction(PlayerFallOut);
        else
            PlayerFallOut();
    }
    public void PlayerFallOut(string none =null)
    {
        playerfallong = false;
        if (PlayerStat.instance.hp > 1)
        {
            playerjumpaccept();
            Rigidbody rb = null;
            if (CurrentPlayer.TryGetComponent<Rigidbody>(out rb))
            {
                rb.velocity = Vector3.zero;
            }
            //if(!AlwaysInvincible)
            CurrentPlayer.transform.position = PlayerSpawnManager.Instance.CurrentCheckPoint.transform.position;
            CurrentPlayer.DamagedIgnoreInvincible(1);
            PlayerFallEvent?.Invoke();
            Debug.Log("체력 남은 상태로 playerfallout 호출");
        }
        else
        {
            Debug.Log("체력이 없는 상태로 palyerfallout 호출");
            playerfallong = false;
            CurrentPlayer.DamagedIgnoreInvincible(1);
            //if (CurrentPlayer != null)
            //{
            //    CurrentPlayer.DamagedIgnoreInvincible(1);
            //    CurrentPlayer = null;
            //}
        }




    }
    private void FixedUpdate()
    {
        //if (CurrentType != TransformType.Default)
        //{
        //    CurrentPower -= Time.deltaTime;

        //}
        if (CurrentPlayer != null && CharacterAutoFallEvent && CurrentPlayer.transform.position.y < -Mathf.Abs(characterFallLimit) + -5&&!playerfallong)
            PlayerFallEventInvoke();


        


        #region 캐릭터 조작
        if (KeySettingManager.instance == null)
        {
            //if ((CurrentPlayer != null && !formChange) && !CantHandle)
            //    charactermove();
            Debug.Log("KeysettingCharacterMove()동작안함");
        }
        else
        {
            if ((CurrentPlayer != null && !formChange) && !CantHandle)
                KeysettingCharactermove();
        }
        #endregion
    }
    public bool CantHandle;
    //public float CantHandleTimer;
    #region 변신 시스템
    #region 변수
    public TransformType CurrentType = 0;
    Dictionary<TransformType, GameObject> PlayerTransformList = new Dictionary<TransformType, GameObject>();

    Dictionary<TransformType, GameObject> CreatedTransformlist = new Dictionary<TransformType, GameObject>();

    #endregion
    public void registerRemoteUI(GameObject obj)
    {
        RemoteTransform transform;
        //if (
        //    obj.TryGetComponent<RemoteTransform>(out transform))
        //{
        //    transform.RemoteObjectEvent += ingameUIManger.UpdateInteractUI;
        //}
    }
    public void transformed(TransformType type, Action eventhandler = null)
    {

        interactobject = null;
        transformevent?.Invoke();
        #region Type 변경
        //if (CurrentType == type)
        //    return;
        CurrentType = type;
        #endregion
        CreateModelByCurrentType(eventhandler);
    }
    void userestoredtype()
    {
        if (CurrentPower > 0)
        {
            transformed(retoretype);
        }
    }
    public float defromUpPosition;
    public void Deform()
    {
        if (CurrentPlayer != null)
            lastDirection = PlayerStat.instance.direction;
        if (CurrentType == TransformType.ironform)
        {
            if(GameManager.instance !=null)
                GameManager.instance.ironUIobject.SetActive(false);
        }

        transformed(TransformType.Default);
        if (LastTransformPlace != null)
        {
            LastTransformPlace.transform.position = Playerprefab.transform.position;
            LastTransformPlace.gameObject.SetActive(true);
            LastTransformPlace = null;
            CurrentPlayer.transform.Translate(Vector3.up * defromUpPosition);
        }
        PlayerStat.instance.direction = lastDirection;


    }
    void CreateModelByCurrentType(Action eventhandler = null)
    {

        if ((int)CurrentType < PlayerTransformList.Count)
        {
            Debug.Log("타입 크기 만족함");
            #region 플레이어 프리팹 교체
            Transform tf = null;
            if (Playerprefab != null)
            {

                tf = Playerprefab.transform;
                CurrentPlayer = null;
            }

            if (Playerprefab != null)
                Playerprefab.SetActive(false);
            GameObject p;
            if (CreatedTransformlist.TryGetValue(CurrentType, out p))
            {
                p.gameObject.SetActive(true);

            }
            else
            {
                p = Instantiate(PlayerTransformList[CurrentType]);
                CreatedTransformlist.Add(CurrentType, p);
                if (CurrentType == TransformType.remoteform)
                {
                    registerRemoteUI(p);
                }
            }

            Playerprefab = p;
            #endregion
            #region 위치 동기화


            p.transform.position = tf.position;
            //p.transform.rotation = tf.rotation;
            canthandle handle;
            EventHandle Ehandler;
            if (p.TryGetComponent<canthandle>(out handle))
            {
                CurrentPlayer = null;
            }
            else
            {
                CurrentPlayer = p.GetComponent<Player>();
            }
            if (p.TryGetComponent<EventHandle>(out Ehandler))
            {

                Ehandler.GetEvent(eventhandler);
            }

            #endregion
            if (formChange)
            {
                CurrentPlayer.transformENdAnimation();

            }
            }
        else
            Debug.Log("ListOutofRangeError");
    }
    #endregion
    #region 플레이어 기본 조작
    public float DeTransformtime = 2;
    float DeTransformtimer = 0;

    public void RegisterChange3DEvent(Action a)
    {
        Dimensionchangeevent += a;
    }

    private void Update()
    {
        if (inputTimer > 0)
        {
            inputTimer -= Time.deltaTime;
        }
        if (Light2D != null)
        {
            if ((int)PlayerStat.instance.MoveState < 4)
            {
                Light2D.gameObject.SetActive(true);
            }
            else
            {
                Light2D.gameObject.SetActive(false);
            }
        }
        if (doubleUpInput || doubleDownInput)
            onAttack = false;
        else
            onAttack = true;

        if (interactobject != null && calculateInteractobjectNRemoteObjectDistance() && !CurrentPlayer.downAttack)
        {
      
                ingameUIManger.UpdateInteractUI(interactobject.GetGameObject());
            //ladder는 resultPoint를 gameobject반환값으로 하기
        }else if (remoteobject != null && !calculateInteractobjectNRemoteObjectDistance())
        {
            ingameUIManger.updateinteractobjectForRemote(remoteobject.gameObject);
        }
        else
        {
            ingameUIManger.InteractTargetUI.SetActive(false);
        }
        
        if (alwaysFuncActive && CurrentPlayer != null)
        {
            if (AlwaysInvincible)
            {
                CurrentPlayer.onInvincible = true;
            }
            else
                CurrentPlayer.onInvincible = false;
        }

    }
    [Header("키 두번 입력에 대한 처리")]
    public bool firstUpInput;
    public bool doubleUpInput;
    float inputTimer;
    public float inputTime;
    public bool firstDownInput;
    public bool doubleDownInput;
    [Header("일반 or 스킬 체크")]
    public bool onAttack;

    //[HideInInspector]
    public bool DImensionChangeDisturb;
    event Action Dimensionchangeevent;
    event Action CAmeraChangeevent;
    event Action camerachangeafterevent;
    event Action CorutineRegisterEvent;
    IEnumerator CameraRotateCorutine;
    public void registerCameraChangeAfterEvent(Action a)
    {
        camerachangeafterevent += a;
    }
    public void registerCameraChangeAction(Action a)
    {
        CAmeraChangeevent += a;
    }
    public void invokeccamerachangeaction()
    {
        CAmeraChangeevent?.Invoke();
    }
    public void registerCorutineRegisterEvent(Action CorutineRegister)
    {
        this.CorutineRegisterEvent += CorutineRegister;
    }
    public void RegisterCameraRotateCorutine(IEnumerator corutine)//외부에서 받는 중
    {
        CameraRotateCorutine = corutine;

    }
    IEnumerator InvokeDimensionEvent()
    {
        Dimensionchangeevent?.Invoke();
        yield return null;
    }

  public  bool Changing;
    IEnumerator ChangeDimension()
    {
        Changing = true;
        changedimentiosnsfxEvent.Invoke();
        CorutineRegisterEvent?.Invoke();
        //3D로 갈 때는 이벤트 먼저, 그 후 카메라
        //2D로 갈 때는 카메라 먼저, 그 후 이벤트
        CurrentCamera.GetComponent<CameraManager_Switching2D3D>()
         .trans3D = !CurrentCamera.GetComponent<CameraManager_Switching2D3D>()
         .trans3D;
        CurrentCamera.GetComponent<CameraManager_Switching2D3D>().UpdatePlayerMovestate();

        if (CurrentCamera.GetComponent<CameraManager_Switching2D3D>()
            .trans3D)
        {//2D에서 3D로

            yield return StartCoroutine(InvokeDimensionEvent());

            //이벤트 처리

            if (CameraRotateCorutine != null)
            {
                CAmeraChangeevent?.Invoke();
                yield return StartCoroutine(CameraRotateCorutine);
                camerachangeafterevent?.Invoke();
            }
            //카메라처리
        }
        else
        {



            if (CameraRotateCorutine != null)
            {
                yield return StartCoroutine(CameraRotateCorutine);
                CAmeraChangeevent?.Invoke();
                camerachangeafterevent?.Invoke();

            }
            yield return StartCoroutine(InvokeDimensionEvent());



        }
        PlayerHandler.instance.CurrentPlayer.SetWallcheck(false);
        //이벤트 완
        Changing = false;


    }
    bool inputJump, inputDimension, inputInteract, inputSkill, inputAttack;
    void KeysettingCharactermove()
    {
        if (GameManager.instance.tutoInteract) return;
        if (!CurrentPlayer.downAttack /*&& GameManager.instance.moveTuto*/)
        {
            CurrentPlayer.Move();
        }
        if ((Input.GetKey(KeySettingManager.instance.DimensionChangeKeycode) || KeySettingManager.instance.DimensionPad() || SimpleInput.GetButton("DimensionChange")) && !Changing && !DImensionChangeDisturb && GameManager.instance.dimensionTuto)
        {            
            if (ladderCheck || ladderInteract || inputDimension) return;
            inputDimension = true;
            StartCoroutine(ChangeDimension());
            //Dimensionchangeevent?.Invoke();

        }

        if (!Input.GetKey(KeySettingManager.instance.DimensionChangeKeycode) && !KeySettingManager.instance.DimensionPad() 
            && !SimpleInput.GetButton("DimensionChange")&& !Changing)
            inputDimension = false;

        if (InteractTimer > 0)
            InteractTimer -= Time.deltaTime;


        if (interactobject != null && !CurrentPlayer.downAttack&& calculateInteractobjectNRemoteObjectDistance())
        {
            if ((Input.GetKey(KeySettingManager.instance.InteractKeycode) || KeySettingManager.instance.InteractPad() || SimpleInput.GetButton("Interact")) && InteractTimer <= 0)
            {
                if (!inputInteract)
                {
                    inputInteract = true;

                    interactevent?.Invoke();
                    interactobject.Active(PlayerStat.instance.direction);
                    interactobject = null;

                    InteractTimer = PlayerStat.instance.InteractDelay;
                }
            }
        }

        if (!Input.GetKey(KeySettingManager.instance.InteractKeycode) && !SimpleInput.GetButton("Interact") && !KeySettingManager.instance.InteractPad())
            inputInteract = false;

        if(!jumprestrict)
        if (CurrentPlayer.onInterarctive && (int)PlayerStat.instance.MoveState < 4)
        {

            if ((Input.GetKey(KeySettingManager.instance.jumpKeycode) || KeySettingManager.instance.JumpPad() || SimpleInput.GetButton("Jump")) && !Input.GetKey(KeyCode.DownArrow)
                 && !inputJump)
            {
                    inputJump = true;
                    if (CurrentPlayer.jumpBufferTimer <= 0)
                        CurrentPlayer.GetJumpBuffer();
                    else
                        CurrentPlayer.GetDounleZinput();


            }
            else
            {
                CurrentPlayer.jumpLimitInput = false;
                /*if(CurrentPlayer.onGround || CurrentPlayer.isJump)
                    CurrentPlayer.jumpLimitInput = false;*/
            }

        }
        else
        {
            if ((Input.GetKey(KeySettingManager.instance.jumpKeycode) || KeySettingManager.instance.JumpPad() || SimpleInput.GetButton("Jump")) && !inputJump
                  )
            {
                    inputJump = true;

                    if (CurrentPlayer.jumpBufferTimer <= 0)
                        CurrentPlayer.GetJumpBuffer();
                    else
                        CurrentPlayer.GetDounleZinput();


                    
                }
                else
            {
                CurrentPlayer.jumpLimitInput = false;
                /*if(CurrentPlayer.onGround || CurrentPlayer.isJump)
                    CurrentPlayer.jumpLimitInput = false;*/
            }
        }
        //if (!Input.GetKey(KeySettingManager.instance.jumpKeycode))
        //{
        //    CurrentPlayer.jumphold();
        //}

        if (!Input.GetKey(KeySettingManager.instance.jumpKeycode) && !KeySettingManager.instance.JumpPad() && !SimpleInput.GetButton("Jump"))
            inputJump = false;
            

        if (!ladderInteract)
        {

            //if (Input.GetKey(KeySettingManager.instance.DeformKeycode))
            //{
            //    if (CurrentType != TransformType.Default) { 
            //                Deform();
                    

            //    }
            //}



            if ((Input.GetKey(KeySettingManager.instance.DownAttackKeycode) || KeySettingManager.instance.DownAttackPad() || SimpleInput.GetButton("DownAttack"))&& !CurrentPlayer.onGround/*&&
                PlayerInventory.instance.checkessesntialitem("item01")*/)
            {
                CurrentPlayer.DownAttack();
            }

            if (/*doubleUpInput &&*/ (Input.GetKey(KeySettingManager.instance.InteractKeycode) || KeySettingManager.instance.InteractPad() || SimpleInput.GetButton("Interact")) && CurrentType != TransformType.Default)
            {
                if (!inputSkill)
                {
                    inputSkill = true;
                    CurrentPlayer.Skill1();

                    Skill1InputTimer = Skill1InputCheck;
                }
            }
            if ((!Input.GetKey(KeySettingManager.instance.InteractKeycode)) && !KeySettingManager.instance.SkillPad() && !SimpleInput.GetButton("Interact") && Skill1InputTimer <= 0)
                inputSkill = false;
            if ((Input.GetKey(KeySettingManager.instance.AttackKeycode) || KeySettingManager.instance.AttackPad() || SimpleInput.GetButton("Attack")) /*&& Skill1InputTimer <= 0*//* &&
PlayerInventory.instance.checkessesntialitem("item01")*/)
            {
                if (!inputAttack)
                {
                    inputAttack = true;
                    if (CurrentPlayer.attackInputValue < 1 && !CurrentPlayer.attackLimitInput)
                        CurrentPlayer.attackBufferTimer = CurrentPlayer.attackBufferTimeMax;
                }
            }
            if (!Input.GetKey(KeySettingManager.instance.AttackKeycode) && !KeySettingManager.instance.AttackPad() && !SimpleInput.GetButton("Attack"))
                inputAttack = false;
            if (Skill1InputTimer > 0)
            {
                Skill1InputTimer -= Time.fixedDeltaTime;
                Debug.Log("스킬 쿨타임 감소 중");
            }
        }
    }
    public void DimensionChange()
    {

        StartCoroutine(ChangeDimension());
    }
    void charactermove()
    {
        if (!CurrentPlayer.downAttack)
        {
            CurrentPlayer.Move();
        }
        if (Input.GetKeyDown(KeyCode.Space) && !Changing && !DImensionChangeDisturb)
        {
            DimensionChange();
            //Dimensionchangeevent?.Invoke();

        }

        if (InteractTimer > 0)
            InteractTimer -= Time.deltaTime;


        if (interactobject != null)
        {
            if (Input.GetKeyDown(KeyCode.F) && InteractTimer <= 0)
            {
                interactobject.Active(PlayerStat.instance.direction);
                interactobject = null;

                InteractTimer = PlayerStat.instance.InteractDelay;
            }
        }
        //if (Input.R(KeyCode.C) && !jumprestrict)
        //{


        //    CurrentPlayer.GetJumpBuffer();


        //}
        //else
        //{
        //    CurrentPlayer.jumpLimitInput = false;
        //    /*if(CurrentPlayer.onGround || CurrentPlayer.isJump)
        //        CurrentPlayer.jumpLimitInput = false;*/
        //}
        if (!Input.GetKey(KeyCode.C))
        {
            CurrentPlayer.jumphold();
        }


        if (Input.GetKey(KeyCode.UpArrow))
        {
            if (!firstUpInput && !doubleUpInput && inputTimer <= 0)
            {
                firstUpInput = true;
                inputTimer = inputTime;
            }

            if (!doubleUpInput)
            {
                if (!firstUpInput && inputTimer > 0)
                {
                    doubleUpInput = true;
                }
            }

            if (doubleUpInput)
            {
                switch (CurrentType)
                {
                    case TransformType.remoteform:
                        DeTransformtimer += Time.deltaTime;
                        if (DeTransformtimer > DeTransformtime)
                        {
                            DeTransformtimer = 0;
                            //Deform();
                        }
                        break;
                    default:
                        break;

                }
            }
        }
        else
        {
            firstUpInput = false;
            doubleUpInput = false;
            DeTransformtimer = 0;
        }
        if (Input.GetKey(KeyCode.DownArrow))
        {
            if (!firstDownInput && !doubleDownInput && inputTimer <= 0)
            {
                firstDownInput = true;
                inputTimer = inputTime;
            }

            if (!doubleDownInput)
            {
                if (!firstDownInput && inputTimer > 0)
                {
                    doubleDownInput = true;
                }
            }

            if (Input.GetKey(KeyCode.X) && !CurrentPlayer.onGround && doubleDownInput/*&&
                PlayerInventory.instance.checkessesntialitem("item01")*/)
            {
                CurrentPlayer.DownAttack();
            }
        }
        else
        {
            firstDownInput = false;
            doubleDownInput = false;
        }
        if (doubleUpInput && Input.GetKeyDown(KeyCode.S) && CurrentType != TransformType.Default)
        {
            CurrentPlayer.Skill1();

            Skill1InputTimer = Skill1InputCheck;
        }
        if (Input.GetKey(KeyCode.X) && Skill1InputTimer <= 0/* &&
                PlayerInventory.instance.checkessesntialitem("item01")*/)
        {
            //CurrentPlayer.Attack();
            CurrentPlayer.attackBufferTimer = CurrentPlayer.attackBufferTimeMax;
        }
        if (Skill1InputTimer > 0)
            Skill1InputTimer -= Time.fixedDeltaTime;
        //if (Input.GetKeyDown(KeyCode.Space))
        //{
        //    if (CurrentType == TransformType.Default)
        //        userestoredtype();
        //    else
        //    
        //}


        //CurrentPlayer.Skill2();

    }
    #endregion

    public void LockItemDoor()
    {
        ingameUIManger.interactText.text = GameManager.instance.lockDoor; 
    }

    public void UnlockItemDoor()
    {
        ingameUIManger.interactText.text = GameManager.instance.unlockDoor;
    }
}


public enum TransformType { Default, remoteform, ironform, mouseform,transform1, testtransform }

