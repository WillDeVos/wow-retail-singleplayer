"""Windows visitor custom launcher frontend. Standard Python Tk; no proprietary game code."""
from __future__ import annotations
import argparse
import subprocess
from pathlib import Path
from launcher.versioning import compare, load_client,load_server_manifest,choose_matching_client
from launcher.client_copies import (
    CopyError, CopyPaused, capacity, copy_client, candidates,
    discover_originals, inventory, list_copies, new_copy_path,
    profile, require_verified_copy,
)
from launcher.preferences import load_settings, save_settings
from launcher.admin import AdminError,SoapSession,SSHTunnel
from launcher.portal import apply,restore
from tools.setup_wizard import endpoint

def start(client="",manifest=""):
    import tkinter as tk
    from tkinter import ttk,filedialog,messagebox as msg
    ui=tk.Tk();ui.title("WoW Retail Single-Player — Custom Launcher (client vault)");ui.geometry("860x790")
    var=lambda s="":tk.StringVar(value=s)
    prefs=load_settings()
    discovered=discover_originals()
    detected_original=(client or prefs.get("original") or
        (str(discovered[0]) if len(discovered)==1 else ""))
    cp=var(prefs.get("selected", ""));sp=var(manifest)
    host=var("127.0.0.1");layout=var("windows-all")
    loader=var();info=var("Select a copied client and server.");exp=tk.BooleanVar()
    original_client_root=var(detected_original)
    copies_root=var(prefs.get("copies", ""))
    vault_status=var("First launch: find retail game, inspect storage and choose where to copy it.")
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
    # Launcher-owned first-run wizard: no separate executable, process or Task Scheduler.
    import queue,threading
    messages=queue.Queue()
    vault_state={"plan":None,"options":(),"running":False,"pause":None,
                 "last_target":None,"scan_path":None}
    vault_tab=ttk.Frame(tabs,padding=12)
    tabs.insert(1,vault_tab,text="First launch & client copies")
    vault_tab.columnconfigure(1,weight=1)
    ttk.Label(vault_tab,text="1. Find your existing retail client",
        font=("Segoe UI",12,"bold")).grid(row=0,column=0,columnspan=3,sticky="w")
    ttk.Label(vault_tab,text="The original World of Warcraft installation stays untouched. "
        "We create a separately verified playable copy at the location you choose.",
        wraplength=760,justify="left").grid(row=1,column=0,columnspan=3,sticky="w",pady=8)
    field(vault_tab,2,"Original retail game folder (read only)",original_client_root)
    def browse_original():
        location=filedialog.askdirectory(title="Locate your existing World of Warcraft retail game",
            initialdir=original_client_root.get() or str(Path.home()))
        if location:
            original_client_root.set(location)
            inspect_original_click()
    ttk.Button(vault_tab,text="Browse…",command=browse_original).grid(row=2,column=2)
    if len(discovered)>1 and not detected_original:
        vault_status.set("Several retail installs were found. Use Browse to choose the original.")
    ttk.Label(vault_tab,text="2. Choose where your playable copy will live",
        font=("Segoe UI",12,"bold")).grid(row=3,column=0,columnspan=3,sticky="w",pady=8)
    field(vault_tab,4,"Copy destination (any drive with sufficient free space)",copies_root)
    def browse_destination():
        location=filedialog.askdirectory(title="Choose drive/folder to store our WoW playable copies",
            initialdir=copies_root.get() or str(Path.home()))
        if location:
            copies_root.set(location)
            inspect_capacity()
    ttk.Button(vault_tab,text="Browse…",command=browse_destination).grid(row=4,column=2)
    recommendation=var("Scan your retail installation to see required space and available drives.")
    ttk.Label(vault_tab,textvariable=recommendation,wraplength=760,
        justify="left").grid(row=5,column=0,columnspan=3,sticky="w",pady=7)
    def gb(n):return f"{n/(1024**3):,.1f} GiB"
    def inspect_capacity():
        plan=vault_state["plan"]
        if not plan:
            recommendation.set("Choose your original game folder and press Inspect first.")
            return None
        if not copies_root.get().strip():
            recommendation.set("Choose a destination. We can suggest one with enough space.")
            return None
        try:
            check=capacity(plan,Path(copies_root.get()))
            status="Enough disk space" if check.sufficient else "INSUFFICIENT SPACE — select another drive"
            location="Same volume as the original" if check.same_volume else "Different volume from the original"
            recommendation.set(f"Game: {gb(check.game_bytes)} | Free: {gb(check.free)} | "
                f"Required (including reserve): {gb(check.required)}\n{status} · {location}.")
            return check
        except (CopyError,OSError) as exc:
            recommendation.set("Copy destination refused: "+str(exc))
            return None
    def inspect_original_click():
        if vault_state["running"]:
            return
        path=original_client_root.get().strip()
        if not path:
            vault_status.set("No retail client found automatically. Click Browse and select its game folder.")
            tabs.select(vault_tab)
            return
        vault_status.set("Inspecting original client version and total file sizes (read only)…")
        vault_state["scan_path"]=path
        def worker():
            try:
                plan=inventory(Path(path))
                options=candidates(plan)
                messages.put(("copy_scan",path,plan,options))
            except (CopyError,OSError) as exc:
                messages.put(("copy_scan_error",str(exc)))
        threading.Thread(target=worker,daemon=True).start()
    button(vault_tab,6,"Inspect client and recommend destination",inspect_original_click)
    copy_pct=tk.DoubleVar(value=0.0)
    ttk.Progressbar(vault_tab,variable=copy_pct,maximum=100,mode="determinate").grid(
        row=7,column=0,columnspan=3,sticky="ew",pady=10)
    ttk.Label(vault_tab,textvariable=vault_status,wraplength=750,
        justify="left").grid(row=8,column=0,columnspan=3,sticky="w",pady=7)
    ttk.Label(vault_tab,text="3. Copy and verify your own game files",
        font=("Segoe UI",12,"bold")).grid(row=9,column=0,columnspan=3,sticky="w",pady=8)
    def copy_worker(plan,target,resume):
        try:
            result=copy_client(plan,target,resume=resume,pause=vault_state["pause"],
                progress=lambda event:messages.put(("copy_progress",event)))
            messages.put(("copy_finished",result))
        except (CopyPaused,CopyError,OSError) as exc:
            messages.put(("copy_interrupted",str(exc)))
        except Exception as exc:
            messages.put(("copy_interrupted","Copy failed safely: "+str(exc)[:240]))
    def start_copy(resume=False):
        if vault_state["running"]:
            msg.showwarning("Copy active","A game copy is already being verified.")
            return
        plan=vault_state["plan"]
        if plan is None:
            msg.showwarning("First inspect retail client","Choose the original game and press Inspect.")
            return
        check=inspect_capacity()
        if not check or not check.sufficient:
            msg.showerror("Disk space","Choose a location with enough free space for the entire game.")
            return
        if resume:
            partials=[p for p in list_copies(check.parent)
                if not p.verified and p.version==plan.version
                and p.phase in ("COPYING","PAUSED","FAILED_NOT_ACCEPTED")]
            if not partials:
                msg.showinfo("No incomplete copy","No matching copy is available to resume.")
                return
            target=partials[-1].root
        else:
            target=new_copy_path(plan,check.parent)
            if not msg.askyesno("Create your private playable copy?",
                f"Original (read only):\n{plan.source}\n\nNew playing copy:\n{target}\n\n"
                f"Required: {gb(check.required)}   Free: {gb(check.free)}\n\n"
                "No Windows Scheduled Tasks or other apps will be required. "
                "The copy is not playable until all file checksums pass."):
                return
        vault_state.update({"running":True,"pause":threading.Event(),"last_target":target})
        save_settings(original=str(plan.source),copies=str(check.parent),selected=cp.get())
        vault_status.set(("Resuming" if resume else "Copying")+
            " inside the launcher. Keep it open; Pause stops safely.")
        threading.Thread(target=copy_worker,args=(plan,target,resume),daemon=True).start()
    button(vault_tab,10,"Create playable copy here",lambda:start_copy(False))
    button(vault_tab,11,"Resume interrupted copy",lambda:start_copy(True))
    def pause_copy():
        event=vault_state.get("pause")
        if event and vault_state["running"]:
            event.set()
            vault_status.set("Pause requested. Finishing the current write safely…")
    button(vault_tab,12,"Pause copying (resume later)",pause_copy)
    def select_copy():
        all_copies=[item for item in list_copies(Path(copies_root.get()))
                    if item.verified] if copies_root.get().strip() else []
        if not all_copies:
            msg.showwarning("No completed copy","Copy and verify a local retail client first.")
            tabs.select(vault_tab)
            return
        accepted=None
        if sp.get():
            try:
                accepted=load_server_manifest(Path(sp.get()))
            except (ValueError,OSError) as exc:
                vault_status.set("Server build receipt rejected: "+str(exc))
        compatible=([item for item in all_copies
            if accepted and compare(item.version,accepted).can_launch])
        if compatible:
            chosen=compatible[-1]
            note="Matches the currently accepted server build."
        else:
            chosen=all_copies[-1]
            note="Copy is verified, but a compatible server/connection loader is not proven."
        cp.set(str(chosen.root))
        save_settings(original=original_client_root.get(),copies=copies_root.get(),
                      selected=str(chosen.root))
        refresh()
        vault_status.set(f"Selected playable client {chosen.version}:\n{chosen.root}\n{note}")
    button(vault_tab,13,"Use an existing fully verified copy",select_copy)
    ttk.Label(vault_tab,text="The original installation is never launched or overwritten. "
        "Only SHA-256 verified copies can be selected. A separate compatible server "
        "and connection loader are still required for actual gameplay.",
        wraplength=760,justify="left").grid(row=14,column=0,columnspan=3,sticky="w",pady=8)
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
        select_copy()
    ttk.Button(play,text="Browse…",command=pick_client).grid(row=1,column=2)
    field(play,2,"Server build receipt (.json)",sp)
    def pick_manifest():
        path=filedialog.askopenfilename(filetypes=[("JSON","*.json")])
        if path:sp.set(path);refresh()
    ttk.Button(play,text="Browse…",command=pick_manifest).grid(row=2,column=2)
    ttk.Label(play,textvariable=info,wraplength=760,justify="left").grid(
        row=3,column=0,columnspan=3,sticky="w",pady=8)
    button(play,4,"Check exact client/server versions",refresh)
    button(play,5,"Select an existing verified playable copy",select_copy)
    button(play,6,"Open the client copy setup",lambda:tabs.select(vault_tab))
    ttk.Label(play,text="Only fully verified local copies with matching accepted server builds can launch.",
        wraplength=760).grid(row=7,column=0,columnspan=3,sticky="w",pady=5)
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
        if not outcome.can_launch:
            raise ValueError(outcome.message+"\n"+outcome.recommended_action)
        return outcome,False
    def portal_apply():
        try:
            result,experiment=preflight()
            require_verified_copy(st["client"],Path(copies_root.get()),st["version"])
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
            # A user-owned copied client is mandatory, even if a manifest is forged.
            result,_=preflight()
            require_verified_copy(st["client"],Path(copies_root.get()),st["version"])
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
                if result[0]=="copy_scan":
                    _,path,plan,options=result
                    if path != original_client_root.get().strip():
                        continue
                    vault_state["plan"]=plan
                    vault_state["options"]=options
                    if not copies_root.get().strip():
                        sufficient=[option for option in options if option.sufficient]
                        if sufficient:
                            copies_root.set(str(sufficient[0].parent))
                    inspect_capacity()
                    vault_status.set(f"Found retail {plan.version}: {plan.count:,} files, "
                        f"{gb(plan.bytes)}. Choose a destination with enough space, "
                        "then click Create playable copy. No files have been modified.")
                elif result[0]=="copy_scan_error":
                    vault_state["plan"]=None
                    vault_status.set("Retail client inspection refused: "+result[1]+
                        " Use Browse to choose another folder.")
                elif result[0]=="copy_progress":
                    data=result[1]
                    maximum=max(1,data["bytes_total"])
                    percent=min(100.0,100.0*data["bytes_done"]/maximum)
                    copy_pct.set(percent)
                    vault_status.set(f"{data['phase']} — {percent:.1f}% | "
                        f"{gb(data['bytes_done'])} / {gb(data['bytes_total'])} | "
                        f"{data['files_done']:,} / {data['files_total']:,} files. "
                        "Keep launcher open; Pause saves resumable progress.")
                elif result[0]=="copy_finished":
                    item=result[1]
                    vault_state["running"]=False
                    vault_state["pause"]=None
                    copy_pct.set(100.0)
                    cp.set(str(item.root))
                    save_settings(original=original_client_root.get(),
                        copies=copies_root.get(),selected=str(item.root))
                    refresh()
                    vault_status.set(f"VERIFIED: {item.version} — {item.total:,} files, "
                        f"{gb(item.bytes_total)} SHA-256 checked. Game copy is safe and independent: "
                        f"{item.root}. Real gameplay requires a compatible verified server.")
                    msg.showinfo("Playable client copy verified",
                        "The full game copy is saved at your chosen location and every file "
                        "passed SHA-256 verification. Your Battle.net original was untouched. "
                        "Gameplay also requires a compatible server.")
                elif result[0]=="copy_interrupted":
                    vault_state["running"]=False
                    vault_state["pause"]=None
                    vault_status.set(result[1]+" The copy remains incomplete, "
                        "not launchable; choose Resume copy after checking the original version.")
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
        if vault_state["running"]:
            if not msg.askyesno("Game copy in progress",
                "Closing will interrupt the copy safely. No partial client will be launched. "
                "Open the launcher again and press Resume. Close now?"):
                return
            if vault_state.get("pause"):
                vault_state["pause"].set()
        if st["tunnel"]:st["tunnel"].stop()
        ap.set("");pwd.set("");confirmation.set("")
        ui.destroy()
    ui.protocol("WM_DELETE_WINDOW",close)
    def first_launch():
        valid_saved=None
        if cp.get() and copies_root.get():
            valid_saved=profile(Path(cp.get()))
            if not valid_saved or not valid_saved.verified:
                cp.set("")
        if cp.get() or sp.get():refresh()
        if not valid_saved:
            tabs.select(vault_tab)
        if original_client_root.get():
            inspect_original_click()
        else:
            vault_status.set("No unambiguous retail installation detected. "
                "Click Browse to select the original World of Warcraft game folder.")
    ui.after(300,first_launch)
    ui.mainloop()

def main(argv=None):
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--client-path",default="")
    parser.add_argument("--server-manifest",default="")
    parser.add_argument("--self-test-report",default="",
        help="Source-only packaged executable QA: write a JSON local synthetic-copy receipt")
    args=parser.parse_args(argv)
    if args.self_test_report:
        from tempfile import TemporaryDirectory
        import json
        with TemporaryDirectory(prefix="wowrs-launcher-selftest-") as temp:
            base=Path(temp)
            original=base/"synthetic-retail"
            (original/"_retail_").mkdir(parents=True)
            (original/"Data"/"data").mkdir(parents=True)
            (original/"_retail_"/"Wow.exe").write_bytes(b"synthetic fixture only")
            (original/"Data"/"data"/"data.000").write_bytes(b"synthetic test data only")
            (original/".build.info").write_text(
                "Branch!STRING:0|Active!DEC:1|Version!STRING:0|Product!STRING:0\n"
                "eu|1|12.1.5.70961|wow\n",encoding="utf-8")
            from unittest.mock import patch
            from launcher.client_copies import (
                inventory,copy_client,new_copy_path,require_verified_copy)
            plan=inventory(original)
            with patch("launcher.client_copies.RESERVE_BYTES",1):
                target=new_copy_path(plan,base/"playable")
                receipt=copy_client(plan,target)
            assert receipt.verified and receipt.version=="12.1.5.70961"
            assert require_verified_copy(receipt.exe,target.parent).verified
            report={"qa":"WINDOWS_PORTABLE_LAUNCHER_BUILTIN_COPY_FULL_SHA256",
                    "copy_verified":True,"files":plan.count,
                    "version":receipt.version,"scheduled_tasks_used":False,
                    "publisher_game_files_used":False,"gui_module_imported":True}
        destination=Path(args.self_test_report).expanduser().absolute()
        if destination.exists() or not destination.parent.is_dir():
            raise ValueError("Self-test report destination must be a new local file.")
        destination.write_text(json.dumps(report,sort_keys=True),encoding="utf-8")
        return
    start(args.client_path,args.server_manifest)

if __name__=="__main__":main()
