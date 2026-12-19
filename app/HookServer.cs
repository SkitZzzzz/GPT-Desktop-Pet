using System;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

namespace Frostwing
{
    // Eight Codex background handlers can be active at once. Keep their
    // accepts pending in the Windows I/O completion port, not the UI loop.
    internal sealed class HookServer : IDisposable
    {
        const int Slots=12; // Additional listeners cover overlapping sessions.
        readonly string name;
        readonly Action<HookEvent> notify;
        readonly object gate=new object();
        readonly HashSet<Listener> pending=new HashSet<Listener>();
        PipeSecurity acl;
        bool started,closed;
        Timer retry;

        internal HookServer(Action<HookEvent> callback) : this(HookWire.PipeName,callback) {}
        internal HookServer(string pipeName,Action<HookEvent> callback)
        {
            if(callback==null) throw new ArgumentNullException("callback");
            name=pipeName; notify=callback;
        }

        internal void Start()
        {
            lock(gate) {
                if(closed) throw new ObjectDisposedException("HookServer");
                if(started) return;
                acl=new PipeSecurity();
                acl.SetAccessRuleProtection(true,false);
                // Reject access over SMB, even from the same account.
                acl.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.NetworkSid,null),
                    PipeAccessRights.FullControl,AccessControlType.Deny));
                using(var id=WindowsIdentity.GetCurrent()) {
                    acl.SetOwner(id.User);
                    acl.AddAccessRule(new PipeAccessRule(id.User,
                        PipeAccessRights.FullControl,AccessControlType.Allow));
                }
                started=true;
                try { Refill(); }
                catch { Dispose(); throw; }
            }
        }

        // Called under gate. An open failure during initial startup is
        // reported to the app. Later, a transient failure backs off.
        void Refill(NamedPipeServerStream existing=null)
        {
            while(!closed && pending.Count<Slots) {
                var client=new Listener(this,existing);
                existing=null;
                pending.Add(client);
                try { client.Listen(); }
                catch {
                    pending.Remove(client);
                    client.Close();
                    throw;
                }
            }
        }
        void Recover(NamedPipeServerStream existing=null)
        {
            if(closed) return;
            try { Refill(existing); }
            catch(Exception) {
                if(retry==null)
                    retry=new Timer(delegate {
                        lock(gate) {
                            if(retry!=null) retry.Dispose();
                            retry=null;
                            Recover();
                        }
                    },null,1000,Timeout.Infinite);
            }
        }
        void Finished(Listener item,HookEvent e)
        {
            lock(gate) {
                if(!pending.Remove(item)) return;
                if(closed || e==null) {
                    item.Close();
                    Recover();
                } else Recover(item.Reuse());
            }
            if(e!=null) {
                try { notify(e); } // Consumer dispatches to its UI thread.
                catch(Exception) { } // The window may have closed in flight.
            }
        }
        public void Dispose()
        {
            lock(gate) {
                if(closed) return;
                closed=true;
                if(retry!=null) retry.Dispose();
                retry=null;
                foreach(var item in pending) item.Close();
                pending.Clear();
            }
        }

        sealed class Listener
        {
            readonly HookServer owner;
            readonly NamedPipeServerStream pipe;
            // The extra byte lets us reject any oversized message, including
            // those beginning with a valid request.
            readonly byte[] buffer=new byte[HookWire.Size+1];
            Timer deadline;
            internal Listener(HookServer parent,NamedPipeServerStream existing)
            {
                owner=parent;
                pipe=existing ?? new NamedPipeServerStream(owner.name,PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,PipeTransmissionMode.Message,
                    PipeOptions.Asynchronous,512,512,owner.acl);
            }
            internal void Listen() { pipe.BeginWaitForConnection(Connected,null); }
            void Connected(IAsyncResult result)
            {
                try {
                    pipe.EndWaitForConnection(result);
                    lock(owner.gate) {
                        if(!owner.pending.Contains(this)) return;
                        deadline=new Timer(delegate {owner.Finished(this,null);},null,350,Timeout.Infinite);
                        pipe.BeginRead(buffer,0,buffer.Length,Received,null);
                    }
                } catch(Exception) { owner.Finished(this,null); }
            }
            void Received(IAsyncResult result)
            {
                HookEvent e=null;
                try {
                    int n=pipe.EndRead(result);
                    if(n==HookWire.Size && pipe.IsMessageComplete)
                        e=HookWire.Decode(buffer,n);
                }
                catch(Exception) { } // Partial write, bad peer, timeout or shutdown.
                owner.Finished(this,e);
            }
            // Re-arm the same OS handle after a complete message, keeping the
            // old timer tied to this (now retired) Listener instance.
            internal NamedPipeServerStream Reuse()
            {
                if(deadline!=null)deadline.Dispose();
                try { pipe.Disconnect();return pipe; }
                catch(Exception) { pipe.Dispose();return null; }
            }
            internal void Close()
            {
                if(deadline!=null) deadline.Dispose();
                pipe.Dispose();
            }
        }
    }
}
