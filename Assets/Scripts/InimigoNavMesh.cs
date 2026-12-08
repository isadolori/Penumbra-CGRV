using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(ConeVision))]
public class InimigoNavMesh : MonoBehaviour
{
    private NavMeshAgent agente;
    private ConeVision vision;
    private LancarFeitico feitico;
    [Min(0.1f)] public float distanciaAtaque = 4f;
    [Min(0.1f)] public float intervaloDisparo = 1.5f;
    public bool somenteAtirar;
    private float proximoDisparo;
    public Transform[] waypoints;
    private int waypointAtual;
    private int step = 1;
    private bool patrolFinished;
    public enum TipoCaminho { loop, idaVolta, unico }
    public TipoCaminho tipoCaminho;
    public enum State { Patrol, Chase, Recovery }
    public State CurrentState { get; private set; }
    public PlayerHealth player;
    public float patrolSpeed = 2.0f;
    public float chaseSpeed = 2.5f;
    public float attackRecovery = 1.2f;
    public float chaseStoppingDistance = 0.05f;
    private float recoveryUntil;
    private float patrolStoppingDistance;
    private bool waypointIssued;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        vision = GetComponent<ConeVision>();
        feitico = GetComponentInChildren<LancarFeitico>();
        proximoDisparo = Time.time + 0.6f;
        patrolStoppingDistance = agente.stoppingDistance;
        agente.updateRotation = false;
    }

    void Start()
    {
        if (!player) player = FindFirstObjectByType<PlayerHealth>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (somenteAtirar)
        {
            if (vision.CanSee(player, true)) TentarDisparar(true);
            return;
        }
        if (!agente.isOnNavMesh)
        {
            if (vision.CanSee(player)) TentarDisparar(false);
            return;
        }
        if (CurrentState == State.Recovery)
        {
            if (Time.time < recoveryUntil) return;
            CurrentState = State.Patrol;
            waypointIssued = false;
            Patrulha();
            return;
        }
        if (vision.CanSee(player))
        {
            CurrentState = State.Chase;
            waypointIssued = false;
            if (feitico != null && feitico.Configurado && player != null &&
                (player.transform.position - transform.position).sqrMagnitude <= distanciaAtaque * distanciaAtaque)
            {
                agente.isStopped = true;
                TentarDisparar(false);
                return;
            }
            agente.isStopped = false;
            agente.speed = chaseSpeed;
            agente.stoppingDistance = chaseStoppingDistance;
            if (NavMesh.SamplePosition(player.transform.position, out NavMeshHit hit, 0.6f, agente.areaMask))
                agente.SetDestination(hit.position);
            else agente.ResetPath();
        }
        else
        {
            CurrentState = State.Patrol;
            Patrulha();
        }
        Vector3 direction = agente.desiredVelocity;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    public void Patrulha()
    {
        if (!agente.isOnNavMesh) return;
        agente.speed = patrolSpeed;
        agente.stoppingDistance = patrolStoppingDistance;
        if (patrolFinished || waypoints == null || waypoints.Length == 0)
        { agente.ResetPath(); agente.isStopped = true; return; }
        agente.isStopped = false;
        if (waypointIssued)
        {
            if (agente.pathPending || agente.remainingDistance > agente.stoppingDistance + 0.05f) return;
            if (agente.pathStatus != NavMeshPathStatus.PathComplete) { waypointIssued = false; return; }
            if (tipoCaminho == TipoCaminho.unico && waypointAtual == waypoints.Length - 1)
            { patrolFinished = true; agente.ResetPath(); agente.isStopped = true; return; }
            if (tipoCaminho == TipoCaminho.idaVolta && waypoints.Length > 1)
            {
                if (waypointAtual == waypoints.Length - 1) step = -1;
                else if (waypointAtual == 0) step = 1;
                waypointAtual += step;
            }
            else waypointAtual = (waypointAtual + 1) % waypoints.Length;
        }
        if (waypoints[waypointAtual]) waypointIssued = agente.SetDestination(waypoints[waypointAtual].position);
    }

    private void TentarDisparar(bool girarCorpo)
    {
        if (feitico == null || player == null || Time.time < proximoDisparo) return;
        Vector3 direcao = player.transform.position - transform.position;
        if (direcao.sqrMagnitude > distanciaAtaque * distanciaAtaque) return;
        direcao.y = 0f;
        if (girarCorpo && direcao.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direcao);
        if (feitico.LancarContra(player))
            proximoDisparo = Time.time + intervaloDisparo;
    }

    public bool CanAttack(PlayerHealth target)
    {
        return (feitico == null || !feitico.Configurado) &&
            target == player && CurrentState == State.Chase && vision.CanSee(target);
    }

    public void OnAttackHit()
    {
        CurrentState = State.Recovery;
        recoveryUntil = Time.time + attackRecovery;
        waypointIssued = false;
        if (agente.isOnNavMesh) { agente.ResetPath(); agente.isStopped = true; }
    }
}