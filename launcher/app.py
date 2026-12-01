"""Windows visitor custom launcher frontend. Standard Python Tk; no proprietary game code."""
from __future__ import annotations
import argparse
import subprocess
from pathlib import Path
from launcher.versioning import compare, load_client,load_server_manifest,choose_matching_client
from launcher.admin import AdminError,SoapSession,SSHTunnel
from launcher.portal import apply,restore
from tools.setup_wizard import endpoint

def start(client="",manifest=""):
    import tkinter as tk
    from tkinter import ttk,filedialog,messagebox as msg
    ui=tk.Tk();ui.title("WoW Retail Single-Player — Custom Launcher (preview)");ui.geometry("840x720")
    var=lambda s="":tk.StringVar(value=s)
    cp=var(client);sp=var(manifest);host=var("127.0.0.1");layout=var("windows-all")
    loader=var();info=var("Select your client and server.");exp=tk.BooleanVar()
    au=var();ap=var();email=var();pwd=var();confirmation=var();alias=var();port=var("7878")
    action=var("Create player")
    st={"client":None,"version":None,"server":None,"original":None,"backup":None,"tunnel":None}
    tabs=ttk.Notebook(ui);tabs.pack(fill="both",expand=True,padx=12,pady=8)
    play=ttk.Frame(tabs,padding=10);accounts=ttk.Frame(tabs,padding=10)
    tabs.add(play,text="Client & versions");tabs.add(accounts,text="Player accounts")
    for p in (play,accounts):p.columnconfigure(1,weight=1)
    def field(parent,n,title,val,secret=False):
        ttk.Label(parent,text=title).grid(row=n,column=0,sticky="w",pady=6)
        ttk.Entry(parent,textvariable=val,show="*" if secret else "",width=56).grid(row=n,column=1,sticky="ew",pady=6)
    def button(parent,n,title,action):
        ttk.Button(parent,text=title,command=action).grid(row=n,column=0,columnspan=3,sticky="w",pady=5)
    def refresh():
        st["client"]=None;st["version"]=None;st["server"]=None
        try:
            if cp.get():st["client"],st["version"]=load_client(cp.get())
            if sp.get():st["server"]=load_server_manifest(Path(sp.get()))
            if st["server"]:
                r=compare(st["version"],st["server"])
                info.set("Client: "+str(st["version"] or "UNKNOWN")+" | Server: "+
                  str(st["server"].version or "UNKNOWN")+"\n"+r.state.upper()+": "+r.message+
                  "\n"+r.recommended_action)
            else:info.set("UNKNOWN: No certified server build receipt selected.")
        except (ValueError,OSError) as exc:info.set("REFUSED: "+str(exc))
    ttk.Label(play,text="Your existing client, version checks and safe connection",
              font=("Segoe UI",12,"bold")).grid(row=0,column=0,columnspan=3,sticky="w")
    field(play,1,"Installed game folder",cp)
    def pick_client():
        path=filedialog.askdirectory(title="Choose installed client folder")
        if path:
            if not st["original"]:st["original"]=cp.get()
            cp.set(path);refresh()
    ttk.Button(play,text="Browse…",command=pick_client).grid(row=1,column=2)
    field(play,2,"Server build receipt (.json)",sp)
    def pick_manifest():
        path=filedialog.askopenfilename(filetypes=[("JSON","*.json")])
        if path:sp.set(path);refresh()
    ttk.Button(play,text="Browse…",command=pick_manifest).grid(row=2,column=2)
    ttk.Label(play,textvariable=info,wraplength=760,justify="left").grid(
        row=3,column=0,columnspan=3,sticky="w",pady=8)
    button(play,4,"Check exact client/server versions",refresh)
    def sync():
        if not st["server"] or not st["server"].version:
            msg.showwarning("Unknown version","No supported server version declared.");return
        path=filedialog.askdirectory(title="Select an ALREADY INSTALLED matching game")
        if not path:return
        try:
            exe=choose_matching_client(path,st["server"])
            if not st["original"]:st["original"]=cp.get()
            cp.set(str(exe.parent));refresh()
            msg.showinfo("Local client selected","Matching installed client selected; no files downloaded or modified.")
        except (ValueError,OSError) as exc:msg.showerror("Sync refused",str(exc))
    button(play,5,"Sync client version: select already-installed matching client",sync)
    def restore_choice():
        if st["original"]:cp.set(st["original"]);st["original"]=None;refresh()
    button(play,6,"Revert original client choice",restore_choice)
    ttk.Checkbutton(play,text="EXPERIMENTAL: I accept that mismatched builds may break gameplay",
                    variable=exp).grid(row=7,column=0,columnspan=3,sticky="w",pady=5)
    ttk.Label(play,text="Server layout").grid(row=8,column=0,sticky="w")
    ttk.Combobox(play,textvariable=layout,state="readonly",
         values=["windows-all","windows-client-windows-server","windows-client-ubuntu-server"],
         width=35).grid(row=8,column=1,sticky="w")
    field(play,9,"Server private address",host)
    def mode():return "local" if layout.get()=="windows-all" else "lan"
    def preflight():
        refresh()
        if not st["client"] or not st["server"]:raise ValueError("Select valid client + server manifest.")
        endpoint(host.get(),mode())
        outcome=compare(st["version"],st["server"])
        if outcome.state=="unknown":raise ValueError(outcome.message)
        experiment=outcome.state=="mismatch" and exp.get()
        if outcome.state=="mismatch" and not experiment:
            raise ValueError(outcome.recommended_action)
        if experiment and not msg.askyesno("VERSION MISMATCH — HIGH RISK",
            outcome.message+"\n"+outcome.recommended_action+"\nAttempt anyway?"):
            raise ValueError("Experimental connection rejected.")
        return outcome,experiment
    def portal_apply():
        try:
            result,experiment=preflight()
            if not msg.askyesno("Back up and change only Config.wtf?",
                "This backs up your file privately, then edits only SET portal. "
                "It never modifies Wow.exe.\n"+result.message):return
            d=st["client"].parent
            receipt=apply(d/"WTF"/"Config.wtf",d,host.get(),mode(),
                          verified=result.can_launch,experimental_acknowledged=experiment)
            st["backup"]=receipt.backup if receipt.changed else None
            msg.showinfo("Portal saved","Client portal set; compatibility is not guaranteed.")
        except (ValueError,OSError) as exc:msg.showerror("Refused",str(exc))
    button(play,10,"Back up + apply Config.wtf portal (opt-in)",portal_apply)
    def portal_rollback():
        if not st["backup"] or not st["client"]:
            msg.showwarning("No backup","This launcher session has no previous backup.");return
        if not msg.askyesno("Restore","Restore previous Config.wtf?"):return
        try:
            d=st["client"].parent
            restore(d/"WTF"/"Config.wtf",d,st["backup"])
            msg.showinfo("Restored","Original client portal restored.")
        except (ValueError,OSError) as exc:msg.showerror("Restore refused",str(exc))
    button(play,11,"Restore previous Config.wtf",portal_rollback)
    field(play,12,"Verified connection loader EXE",loader)
    def pick_loader():
        path=filedialog.askopenfilename(filetypes=[("EXE","*.exe")])
        if path:loader.set(path)
    ttk.Button(play,text="Browse…",command=pick_loader).grid(row=12,column=2)
    def play_click():
        try:
            result,_=preflight()
            if not st["server"].connection_loader_verified:
                raise ValueError("No compatible client connection loader verified by server receipt.")
            exe=Path(loader.get()).resolve()
            d=st["client"].parent.resolve()
            root=d.parent if d.name.lower()=="_retail_" else d
            if (not exe.is_file() or exe.suffix.lower()!=".exe" or
                exe==st["client"] or not exe.is_relative_to(root)):
                raise ValueError("Use a verified separate connection loader inside your game directory.")
            if not msg.askyesno("Launch?",result.message+"\nStart user-provided verified loader?"):return
            subprocess.Popen([str(exe)],cwd=str(root),close_fds=True)
            info.set("Loader started; authenticated gameplay still needs verification.")
        except (ValueError,OSError) as exc:msg.showerror("Launch refused",str(exc))
    button(play,13,"Launch selected compatible connection loader",play_click)

    ttk.Label(accounts,text="Owner-only player accounts — no console commands to type",
              font=("Segoe UI",12,"bold")).grid(row=0,column=0,columnspan=3,sticky="w")
    ttk.Label(accounts,text="Use a restricted existing SOAP admin, bound to server 127.0.0.1 only. "
        "Remote management requires encrypted SSH tunnel. Passwords never saved to disk.",
        wraplength=760).grid(row=1,column=0,columnspan=3,sticky="w",pady=8)
    field(accounts,2,"SOAP admin login",au)
    field(accounts,3,"SOAP admin password",ap,True)
    field(accounts,4,"SSH alias (blank = local)",alias)
    field(accounts,5,"Local SOAP port",port)
    def tunnel():
        if st["tunnel"]:return
        if not alias.get().strip():msg.showinfo("Local","Using loopback SOAP.");return
        try:
            t=SSHTunnel(alias.get().strip());t.start()
            st["tunnel"]=t;port.set("17878")
            msg.showinfo("SSH","Encrypted tunnel connected to server loopback SOAP.")
        except AdminError as exc:msg.showerror("SSH tunnel refused",str(exc))
    button(accounts,6,"Connect local / create secure SSH tunnel",tunnel)
    def session():return SoapSession(au.get().strip(),ap.get(),int(port.get()))
    def probe():
        try:
            session().probe()
            msg.showinfo("Connected","Authorized SOAP access confirmed.")
        except (AdminError,ValueError) as exc:msg.showerror("Admin refused",str(exc))
    button(accounts,7,"Test owner administration connection",probe)
    field(accounts,8,"Player email",email)
    field(accounts,9,"Player password",pwd,True)
    field(accounts,10,"Confirm password",confirmation,True)
    ttk.Combobox(accounts,textvariable=action,state="readonly",
         values=["Create player","Change password","Add game account","List game accounts"],
         width=36).grid(row=11,column=1,sticky="w",pady=10)
    ttk.Label(accounts,text="Action").grid(row=11,column=0,sticky="w")
    def manage():
        if not msg.askyesno("Confirm admin action",action.get()+" for "+email.get()+
              "?\nServer-side SOAP may audit commands containing passwords."):return
        try:
            api=session();name=email.get().strip()
            if action.get()=="Create player":out=api.create_player(name,pwd.get(),confirmation.get())
            elif action.get()=="Change password":out=api.change_password(name,pwd.get(),confirmation.get())
            elif action.get()=="Add game account":out=api.add_game_account(name)
            else:out=api.list_game_accounts(name)
            msg.showinfo("Server result",out[:1500] or "No result.")
        except (AdminError,ValueError) as exc:msg.showerror("Action refused",str(exc))
        finally:pwd.set("");confirmation.set("")
    button(accounts,12,"Execute selected account operation",manage)
    ttk.Label(accounts,text="No GM privilege changes, remote SQL, deletion or arbitrary commands.",
              wraplength=760).grid(row=13,column=0,columnspan=3,sticky="w")
    ttk.Label(ui,text="SOURCE PREVIEW: no complete compatible server or proprietary connection loader is shipped.",
              foreground="#805b1a").pack(anchor="w",padx=15,pady=6)
    def close():
        if st["tunnel"]:st["tunnel"].stop()
        ap.set("");pwd.set("");confirmation.set("")
        ui.destroy()
    ui.protocol("WM_DELETE_WINDOW",close)
    if cp.get() or sp.get():refresh()
    ui.mainloop()

def main(argv=None):
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--client-path",default="")
    parser.add_argument("--server-manifest",default="")
    args=parser.parse_args(argv);start(args.client_path,args.server_manifest)

if __name__=="__main__":main()
