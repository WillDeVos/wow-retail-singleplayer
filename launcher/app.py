"""Windows visitor custom launcher frontend. Standard Python Tk; no proprietary game code."""
from __future__ import annotations
import argparse
import subprocess
from pathlib import Path
from launcher.versioning import compare, load_client,load_server_manifest,choose_matching_client
from launcher.client_vault import (
    read_vault, choose_client, require_snapshot_launch,
    standard_windows_vault_root, standard_windows_play_root,
    queue_snapshot_on_windows, discover_original_client,
)
from launcher.admin import AdminError,SoapSession,SSHTunnel
from launcher.portal import apply,restore
from tools.setup_wizard import endpoint

def start(client="",manifest=""):
    import tkinter as tk
    from tkinter import ttk,filedialog,messagebox as msg
    ui=tk.Tk();ui.title("WoW Retail Single-Player — Custom Launcher (client vault)");ui.geometry("860x790")
    var=lambda s="":tk.StringVar(value=s)
    detected_original=discover_original_client() if not client else Path(client)
    selected_original=str(detected_original) if detected_original else ""
    cp=var("");sp=var(manifest);host=var("127.0.0.1");layout=var("windows-all")
    loader=var();info=var("Select your client and server.");exp=tk.BooleanVar()
    original_client_root=var(selected_original)
    vault_root=var(str(standard_windows_vault_root()))
    play_root=var(str(standard_windows_play_root()))
    vault_status=var("Client preservation not checked; only source-built verified copies may be launched.")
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
    vault_tab=ttk.Frame(tabs,padding=10)
    tabs.insert(1,vault_tab,text="Safe client snapshots")
    vault_tab.columnconfigure(1,weight=1)
    vault_state={"snapshots":(), "decision":None}
    ttk.Label(vault_tab,text="Protect your client from Battle.net updates",
        font=("Segoe UI",12,"bold")).grid(row=0,column=0,columnspan=3,sticky="w")
    ttk.Label(vault_tab,text="Battle.net keeps the original; we only copy into your own independent versioned vault. "
        "No game data or account information is ever uploaded to GitHub.",
        wraplength=755,justify="left").grid(row=1,column=0,columnspan=3,sticky="w",pady=8)
    field(vault_tab,2,"Original Battle.net game folder (READ ONLY)",original_client_root)
    field(vault_tab,3,"Preserved archives (independent physical disk)",vault_root)
    field(vault_tab,4,"Writable play copies (separate from archive)",play_root)
    ttk.Label(vault_tab,textvariable=vault_status,wraplength=750,
        justify="left").grid(row=5,column=0,columnspan=3,sticky="w",pady=10)
    def inspect_vault():
        original_version=None
        official=None
        try:
            if original_client_root.get():
                official=Path(original_client_root.get())
                _,original_version=load_client(str(official))
            if sp.get():
                st["server"]=load_server_manifest(Path(sp.get()))
        except (ValueError,OSError) as exc:
            vault_status.set("Original/receipt inspection refused: "+str(exc))
        path=Path(vault_root.get()) if vault_root.get().strip() else Path(".")
        snapshots=read_vault(path,path.parent/"operations",official_root=official)
        decision=choose_client(original_version,st.get("server"),snapshots)
        vault_state["snapshots"]=snapshots;vault_state["decision"]=decision
        lines=["Original: "+str(original_version or "UNKNOWN"),
               "Saved snapshots: "+str(len(snapshots)),
               "Verified: "+str(sum(x.verified for x in snapshots))]
        lines.extend(
            x.version+" | "+x.phase+(" [SEALED]" if x.verified else " [NOT READY]")
            for x in snapshots[-6:]
        )
        lines.append(decision.reason)
        vault_status.set("\n".join(lines))
        return decision
    def select_preserved():
        decision=inspect_vault()
        if decision.snapshot is None:
            msg.showwarning("No certified preserved client",decision.reason)
            return
        play=Path(play_root.get())
        working=read_vault(play,play.parent/"operations",
            official_root=Path(original_client_root.get()) if original_client_root.get() else None)
        ready=choose_client(decision.current_version,st.get("server"),working)
        if ready.snapshot is None:
            msg.showwarning("Writable play copy required",
                "A verified matching archived version exists but a separate writable play copy is not ready. "
                "Use the button below to prepare a play copy. Archived masters are never launched.")
            return
        cp.set(str(ready.snapshot.root))
        refresh()
        msg.showinfo("Safe play copy selected",
            "The original Battle.net install and preserved master archive remain untouched.")
    button(vault_tab,6,"Check original, server and saved copies",inspect_vault)
    button(vault_tab,7,"Select verified working copy matching the server",select_preserved)
    def preserve_click():
        if not original_client_root.get() or not vault_root.get():
            msg.showerror("Missing folders","Choose the original game and an independent physical drive vault.")
            return
        vault_status.set("Queuing versioned independent copy with Windows Scheduled Tasks…")
        def background():
            try:
                result=queue_snapshot_on_windows(Path(original_client_root.get()),Path(vault_root.get()))
                messages.put(("vault",result["qa"]+" — "+
                    str(result.get("version",""))+"; no original files changed"))
            except (OSError,ValueError) as exc:
                messages.put(("vault","Preservation refused: "+str(exc)))
        threading.Thread(target=background,daemon=True).start()
    button(vault_tab,8,"Preserve official client (independent Scheduled Task)",preserve_click)
    def prepare_working_copy():
        decision=inspect_vault()
        if decision.snapshot is None:
            msg.showwarning("No accepted archived version",decision.reason)
            return
        if not play_root.get().strip():
            msg.showwarning("Missing working folder","Choose the separate writable playing-copy directory.")
            return
        vault_status.set("Scheduling a separate writable play copy of the archived master…")
        def background():
            try:
                result=queue_snapshot_on_windows(decision.snapshot.root,Path(play_root.get()))
                messages.put(("vault",result["qa"]+" — play copy "+str(result.get("version",""))))
            except (OSError,ValueError) as exc:
                messages.put(("vault","Working-copy creation refused: "+str(exc)))
        threading.Thread(target=background,daemon=True).start()
    button(vault_tab,9,"Create writable play copy from the verified master",prepare_working_copy)
    ttk.Label(vault_tab,text="A copy is NOT eligible for play until its entire file inventory "
        "and all SHA256 hashes match. Auto-updates to the original never overwrite "
        "a prior sealed snapshot. Server/protocol acceptance is required separately.",
        wraplength=750,justify="left").grid(row=10,column=0,columnspan=3,sticky="w",pady=8)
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
    field(play,1,"Selected VERIFIED writable play copy",cp)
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
    button(play,5,"Select certified versioned working copy",select_preserved)
    def restore_choice():
        if st["original"]:cp.set(st["original"]);st["original"]=None;refresh()
    button(play,6,"Restore previous UI selection (NEVER launch original)",restore_choice)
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
            require_snapshot_launch(st["client"],Path(play_root.get()),
                Path(play_root.get()).parent/"operations",
                Path(original_client_root.get()) if original_client_root.get() else None,st["server"])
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
            # Never run the Blizzard-managed original installation: only an accepted copy.
            decision=inspect_vault()
            if decision.should_preserve_current and original_client_root.get():
                preserve_click()
            result,_=preflight()
            require_snapshot_launch(st["client"],Path(play_root.get()),
                Path(play_root.get()).parent/"operations",
                Path(original_client_root.get()) if original_client_root.get() else None,st["server"])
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
    # Owner-reviewed update tab; no automatic game client or database modification.
    import queue,threading,webbrowser
    from launcher.update_feed import check_updates,release_notes_summary,UpdateError
    from launcher.update_install import (bits_download,package_manifest,InstallationError,
                                         install_server_windows,restore_server_windows)
    updates=ttk.Frame(tabs,padding=12)
    tabs.add(updates,text="Updates & backups")
    updates.columnconfigure(1,weight=1)
    release_state=var("Not checked. Only stable public GitHub Releases are accepted.")
    component=var("launcher-windows")
    stage_folder=var(str(Path.home()/".wow-retail-singleplayer"/"updates"/"staging"))
    server_folder=var()
    backup_root=var(str(Path.home()/".wow-retail-singleplayer"/"updates"))
    db_receipt=var()
    restore_receipt=var()
    stopped=tk.BooleanVar(value=False)
    update_state={"release":None,"assets":[],"stage":None}
    messages=queue.Queue()
    ttk.Label(updates,text="Updates from verified public GitHub Releases",
              font=("Segoe UI",12,"bold")).grid(row=0,column=0,columnspan=3,sticky="w")
    ttk.Label(updates,text="The official Blizzard retail client is updated ONLY by Blizzard. "
        "No old client copies or copyrighted assets from GitHub.",
        wraplength=750).grid(row=1,column=0,columnspan=3,sticky="w",pady=8)
    ttk.Label(updates,textvariable=release_state,wraplength=730,justify="left").grid(
        row=2,column=0,columnspan=3,sticky="w",pady=8)
    notes=tk.Text(updates,height=9,width=80,wrap="word")
    notes.grid(row=3,column=0,columnspan=3,sticky="nsew",pady=7)
    notes.insert("1.0","No stable release information checked yet.")
    notes.configure(state="disabled")
    def update_notes(txt):
        notes.configure(state="normal");notes.delete("1.0","end")
        notes.insert("1.0",txt[:10000]);notes.configure(state="disabled")
    def post_check():
        try:
            release,pending=check_updates()
            messages.put(("check",release,pending,None))
        except (UpdateError,OSError) as exc:messages.put(("error",str(exc)))
    def check_now():
        release_state.set("Checking latest stable public GitHub Release…")
        threading.Thread(target=post_check,daemon=True).start()
    ttk.Button(updates,text="Check GitHub for updates",command=check_now).grid(
        row=4,column=0,columnspan=2,sticky="w",pady=6)
    def open_notes():
        release=update_state["release"]
        if release:webbrowser.open(release.url)
    ttk.Button(updates,text="Read GitHub Release notes",command=open_notes).grid(
        row=4,column=2,sticky="w",pady=6)
    ttk.Label(updates,text="Component").grid(row=5,column=0,sticky="w")
    ttk.Combobox(updates,textvariable=component,values=[
        "launcher-windows","server-windows","server-ubuntu","addons","database"],
        state="readonly",width=31).grid(row=5,column=1,sticky="w")
    field(updates,6,"Private staging directory",stage_folder)
    def pick_stage():
        folder=filedialog.askdirectory(title="Choose private update staging directory")
        if folder:stage_folder.set(folder)
    ttk.Button(updates,text="Browse…",command=pick_stage).grid(row=6,column=2)
    def do_stage():
        asset=next((x for x in update_state["assets"] if x.component==component.get()),None)
        if not asset:
            msg.showwarning("No update","No verified applicable stable asset is available.");return
        if not msg.askyesno("Download via Windows BITS?",
             "Download "+asset.name+" from the project's stable GitHub Release using BITS, "
             "then verify GitHub SHA-256 and individual package manifest? No installation will occur."):
            return
        release_state.set("BITS downloading and verifying selected Release asset…")
        def worker():
            try:
                folder=Path(stage_folder.get()).expanduser()
                folder.mkdir(parents=True,exist_ok=True)
                location=bits_download(asset,folder)
                m=package_manifest(asset,location)
                messages.put(("staged",location,len(m["files"]),asset))
            except (UpdateError,InstallationError,OSError) as exc:
                messages.put(("error",str(exc)))
        threading.Thread(target=worker,daemon=True).start()
    ttk.Button(updates,text="Download + verify selected package (BITS)",command=do_stage).grid(
        row=7,column=0,columnspan=3,sticky="w",pady=5)
    field(updates,8,"Stopped Windows server folder",server_folder)
    field(updates,9,"Private backup root",backup_root)
    field(updates,10,"Four-database backup/restore-test receipt",db_receipt)
    ttk.Checkbutton(updates,text="I have STOPPED worldserver/bnetserver and tested all four database restores",
                    variable=stopped).grid(row=11,column=0,columnspan=3,sticky="w",pady=6)
    def apply_update():
        asset=next((x for x in update_state["assets"] if x.component=="server-windows"),None)
        staged=update_state["stage"]
        if not asset or not staged or staged.name!=asset.name:
            msg.showwarning("Not ready","First check and stage a verified Windows server package.");return
        if not stopped.get():
            msg.showwarning("Stop services","Confirm stopped services and database backups first.");return
        if not msg.askyesno("BACKUP THEN UPDATE SERVER",
             "This backs up the old Windows server files and installs the verified package. "
             "All four DB dumps must have passed a disposable restore test. "
             "There is no automatic database migration or production restart.\nProceed?"):
            return
        try:
            receipt=install_server_windows(
                asset,staged,Path(server_folder.get()),private_root=Path(backup_root.get()),
                db_receipt=Path(db_receipt.get()),confirm=True,server_stopped=True)
            restore_receipt.set(str(receipt))
            msg.showinfo("Server files installed","New files installed with a private backup. "
                         "Receipt: "+str(receipt)+"\nDatabase NOT modified. Validate before starting.")
        except (UpdateError,OSError) as exc:msg.showerror("Update refused",str(exc))
    ttk.Button(updates,text="Back up then install Windows server files",command=apply_update).grid(
        row=12,column=0,columnspan=3,sticky="w",pady=5)
    field(updates,13,"Previous private file restore receipt",restore_receipt)
    def restore_update():
        if not stopped.get():
            msg.showwarning("Stop services","Stop game services and confirm before rollback.");return
        if not msg.askyesno("Restore previous server files?",
             "Restore previous server files from verified private backup? "
             "This does NOT roll back database schema changes. Proceed?"):
            return
        try:
            restore_server_windows(Path(restore_receipt.get()),
                                   private_root=Path(backup_root.get()),
                                   confirm=True,server_stopped=True)
            msg.showinfo("Files restored","Prior server files restored. No database changes made.")
        except (UpdateError,OSError,ValueError) as exc:
            msg.showerror("Restore refused",str(exc))
    ttk.Button(updates,text="Restore previous Windows server files",command=restore_update).grid(
        row=14,column=0,columnspan=3,sticky="w",pady=5)
    ttk.Label(updates,text="Ubuntu server, addon and database packages: checksum-verified staging only "
        "until source/license checks and safe remote/database installation QA pass.",
        wraplength=750).grid(row=15,column=0,columnspan=3,sticky="w",pady=8)
    def drain():
        try:
            while True:
                result=messages.get_nowait()
                if result[0]=="vault":
                    vault_status.set(result[1]);inspect_vault()
                elif result[0]=="error":
                    release_state.set("Update check/staging refused: "+result[1])
                elif result[0]=="check":
                    _,release,pending,_=result
                    update_state["release"]=release
                    update_state["assets"]=pending
                    update_state["stage"]=None
                    release_state.set(release_notes_summary(release,pending).split("\n",1)[0])
                    update_notes(release_notes_summary(release,pending))
                elif result[0]=="staged":
                    _,loc,count,asset=result
                    update_state["stage"]=loc
                    release_state.set("Verified "+asset.name+"; "+str(count)+
                                      " package file(s). No installation performed.")
        except queue.Empty:pass
        if ui.winfo_exists():ui.after(200,drain)
    ui.after(200,drain)
    ttk.Label(ui,text="SOURCE PREVIEW: no complete compatible server or proprietary connection loader is shipped.",
              foreground="#805b1a").pack(anchor="w",padx=15,pady=6)
    def close():
        if st["tunnel"]:st["tunnel"].stop()
        ap.set("");pwd.set("");confirmation.set("")
        ui.destroy()
    ui.protocol("WM_DELETE_WINDOW",close)
    if cp.get() or sp.get():refresh()
    def vault_startup_check():
        decision=inspect_vault()
        if decision.should_preserve_current and original_client_root.get() and vault_root.get():
            preserve_click()
    if original_client_root.get() and vault_root.get():
        ui.after(700,vault_startup_check)
    ui.mainloop()

def main(argv=None):
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--client-path",default="")
    parser.add_argument("--server-manifest",default="")
    args=parser.parse_args(argv);start(args.client_path,args.server_manifest)

if __name__=="__main__":main()
