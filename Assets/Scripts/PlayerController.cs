using System.Collections.Generic;
using UnityEngine;

public abstract class Command
{
    public abstract void Execute();
    public abstract void Undo();
}

public class JumpCommand : Command
{
    private readonly PlayerController _receiver;
    private Vector2 _previousPosition;

    public JumpCommand(PlayerController receiver) => _receiver = receiver;

    public override void Execute()
    {
        _previousPosition = _receiver.transform.position;
        _receiver.Jump();
    }

    public override void Undo()
    {
        _receiver.TeleportTo(_previousPosition);
        GameManager.Instance?.LogEvent("Command Undo -> Restored Jump Position");
    }
}

public class SwitchFireModeCommand : Command
{
    private readonly PlayerController _receiver;
    private bool _previousMode;

    public SwitchFireModeCommand(PlayerController receiver) => _receiver = receiver;

    public override void Execute()
    {
        _previousMode = _receiver.isBurstFire;
        _receiver.SetFireMode(!_previousMode);
    }

    public override void Undo()
    {
        _receiver.SetFireMode(_previousMode);
        GameManager.Instance?.LogEvent("Command Undo -> Reverted Fire Mode");
    }
}

public class ShootCommand : Command
{
    private readonly PlayerController _receiver;

    public ShootCommand(PlayerController receiver) => _receiver = receiver;

    public override void Execute() => _receiver.Shoot();
    public override void Undo() { }
}

public class CommandInvoker
{
    private readonly Stack<Command> _commandHistory = new Stack<Command>();

    public void ExecuteCommand(Command command, bool recordForUndo = true)
    {
        command.Execute();
        if (recordForUndo)
        {
            _commandHistory.Push(command);
        }
    }

    public void UndoLastCommand()
    {
        if (_commandHistory.Count > 0)
        {
            _commandHistory.Pop().Undo();
        }
    }
}

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float jumpForce = 7f;
    public bool isBurstFire = false;
    public int baseBulletDamage = 25;

    private float _facingDir = 1f;
    private Rigidbody2D _rb;
    private readonly CommandInvoker _invoker = new CommandInvoker();

    private void Start()
    {
        _rb = GetComponent<Rigidbody2D>();
        SetFireMode(isBurstFire);
    }

    private void Update()
    {
        float move = Input.GetAxisRaw("Horizontal");
        if (move != 0) _facingDir = Mathf.Sign(move);
        _rb.linearVelocity = new Vector2(move * moveSpeed, _rb.linearVelocity.y);

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space))
        {
            if (Mathf.Abs(_rb.linearVelocity.y) < 0.05f)
            {
                _invoker.ExecuteCommand(new JumpCommand(this));
            }
        }

        if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
        {
            _invoker.ExecuteCommand(new ShootCommand(this), false);
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            _invoker.ExecuteCommand(new SwitchFireModeCommand(this));
        }

        if (Input.GetKeyDown(KeyCode.Z))
        {
            _invoker.UndoLastCommand();
        }
    }

    public void Jump()
    {
        _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
    }

    public void TeleportTo(Vector2 pos)
    {
        _rb.linearVelocity = Vector2.zero;
        transform.position = pos;
    }

    public void Shoot()
    {
        ProjectileFactory.Instance.SpawnShot(transform.position, _facingDir, isBurstFire, MyPlugin.Damage);
    }

    public void SetFireMode(bool burst)
    {
        isBurstFire = burst;
        MyPlugin.UpdateWeaponDamage(baseBulletDamage, isBurstFire);
        GameManager.Instance?.NotifyWeaponModeChanged(isBurstFire, MyPlugin.Damage, MyPlugin.IsDllActive);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == "Key")
        {
            GameManager.Instance.CollectKey();
            Destroy(other.gameObject);
        }
        else if (other.gameObject.name == "Door")
        {
            if (GameManager.Instance.HasKey)
                GameManager.Instance.CompleteLevel();
            else
                GameManager.Instance.LogEvent("Door locked! Find the Gold Key first.");
        }
        else if (other.gameObject.name == "Hazard")
        {
            GameManager.Instance.TakeDamage(100);
        }
    }
}