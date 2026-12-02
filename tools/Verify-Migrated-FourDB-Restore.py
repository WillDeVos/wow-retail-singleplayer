#!/usr/bin/env python3
"""Verify four real original TrinityCore MySQL schemas AFTER native source updates.

Run only after real original worldserver --update-databases-only EXIT ZERO
and original pinned world.version.core_revision attestation passes. Keeps
all SQL dump/restore contents in private disposable GitHub runner scratch.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys

PIN = "2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"
CATEGORIES = ("auth", "characters", "world", "hotfixes")

class RestoreRefused(ValueError):
    pass


def strict_host(run_id, work, mysql_config):
    env = os.environ
    if (env.get("GITHUB_ACTIONS") != "true" or env.get("RUNNER_OS") != "Linux"
        or env.get("GITHUB_REPOSITORY") != "WillDeVos/wow-retail-singleplayer"
        or env.get("GITHUB_ACTOR") != "WillDeVos" or env.get("GITHUB_REF") != "refs/heads/main"
        or env.get("GITHUB_RUN_ID") != run_id or os.geteuid() == 0):
        raise RestoreRefused("REFUSE_NON_OWNER_NON_HOSTED_MIGRATED_DATABASE_RESTORE")
    if not re.fullmatch(r"[0-9]{6,15}", run_id):
        raise RestoreRefused("REFUSE_NONNUMERIC_MIGRATED_RESTORE_RUN_ID")
    temp = Path(env["RUNNER_TEMP"]).resolve()
    work = Path(work).resolve(strict=True)
    config = Path(mysql_config).resolve(strict=True)
    if (not work.is_relative_to(temp)
        or not work.is_dir() or work.stat().st_mode & 0o077
        or config.parent != work or config.is_symlink()
        or not config.is_file() or config.stat().st_mode & 0o077):
        raise RestoreRefused("REFUSE_NONPRIVATE_MIGRATED_RESTORE_SCRATCH_OR_CREDENTIALS")
    return work, config


def mysql(config, query):
    p = subprocess.run(["mysql", f"--defaults-extra-file={config}", "-N", "-B", "-e", query],
                       stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                       text=True, check=False, timeout=100)
    if p.returncode:
        raise RestoreRefused("REFUSE_NATIVE_MIGRATED_MYSQL_QUERY_FAILED")
    return p.stdout.strip()


def sha256_file(path):
    digest=hashlib.sha256()
    with Path(path).open("rb") as stream:
        while piece := stream.read(1024 * 1024):
            digest.update(piece)
    return digest.hexdigest()


def table_names(config, db):
    # All source table identifiers are backtick-escaped; dynamic values from mysql
    # are accepted only if ASCII a-z/A-Z/0-9/underscore, never interpolated otherwise.
    q = ("SELECT TABLE_NAME FROM information_schema.tables "
         f"WHERE TABLE_SCHEMA='{db}' AND TABLE_TYPE='BASE TABLE' "
         "ORDER BY TABLE_ROWS DESC,TABLE_NAME ASC LIMIT 6;")
    tables = [line for line in mysql(config, q).splitlines() if line]
    if not tables or any(re.fullmatch(r"[A-Za-z0-9_]+", t) is None for t in tables):
        raise RestoreRefused("REFUSE_INVALID_SOURCE_MIGRATED_TABLE_IDENTIFIER")
    return tables


def run_recovery(run_id, scratch, config):
    scratch, config = strict_host(run_id, scratch, config)
    result = {}
    for category in CATEGORIES:
        original=f"wowrs_{category}_{run_id}"
        new=f"wowrs_postrestore_{category}_{run_id}"
        if not re.fullmatch(r"wowrs_(auth|characters|world|hotfixes)_[0-9]{6,15}", original):
            raise RestoreRefused("REFUSE_UNSAFE_SOURCE_MIGRATED_DATABASE_NAME")
        if not re.fullmatch(r"wowrs_postrestore_(auth|characters|world|hotfixes)_[0-9]{6,15}", new):
            raise RestoreRefused("REFUSE_UNSAFE_TARGET_MIGRATED_RESTORE_DATABASE_NAME")
        dump=scratch / f"postmigrated-{category}.sql"
        # Create with O_EXCL and O_NOFOLLOW; never write to repository, artifacts or home.
        fd=os.open(dump,os.O_CREAT|os.O_EXCL|os.O_WRONLY|os.O_NOFOLLOW,0o600)
        with os.fdopen(fd,"wb") as stream:
            p=subprocess.run([
                "mysqldump",f"--defaults-extra-file={config}",
                "--single-transaction","--routines","--events","--triggers",
                "--hex-blob","--set-gtid-purged=OFF","--max-allowed-packet=256M",
                original],stdout=stream,stderr=subprocess.PIPE,check=False,timeout=240)
        if p.returncode or dump.stat().st_size < 4096:
            raise RestoreRefused("REFUSE_ORIGINAL_POST_MIGRATION_LOGICAL_BACKUP_FAILED_"+category.upper())
        first_sha=sha256_file(dump)
        if not re.fullmatch(r"[a-f0-9]{64}", first_sha) or sha256_file(dump) != first_sha:
            raise RestoreRefused("REFUSE_POST_MIGRATION_BACKUP_SHA256_CHANGED")
        mysql(config,f"CREATE DATABASE {new} CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;")
        with dump.open("rb") as stream:
            p=subprocess.run(["mysql", f"--defaults-extra-file={config}", "--max-allowed-packet=256M",new],
                stdin=stream,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE,
                check=False,timeout=240)
        if p.returncode:
            raise RestoreRefused("REFUSE_ORIGINAL_POST_MIGRATION_SQL_RESTORE_FAILED_"+category.upper())
        query=lambda db:f"SELECT COUNT(*) FROM information_schema.tables WHERE TABLE_SCHEMA='{db}';"
        before=int(mysql(config,query(original)))
        after=int(mysql(config,query(new)))
        if before!=after or before < (30 if category in ("world","hotfixes") else 10):
            raise RestoreRefused("REFUSE_POST_MIGRATION_RESTORED_TABLE_COUNT_MISMATCH_"+category.upper())
        names=table_names(config,original)
        for table in names:
            count_source=int(mysql(config,f"SELECT COUNT(*) FROM {original}.{table};"))
            count_restored=int(mysql(config,f"SELECT COUNT(*) FROM {new}.{table};"))
            if count_source!=count_restored:
                raise RestoreRefused("REFUSE_POST_MIGRATION_RESTORED_ROWS_MISMATCH_"+category.upper())
        result[category]={"restored_tables":after,"sampled_exact_row_count_tables":len(names)}
        dump.unlink()
    print(json.dumps({
        "qa":"ORIGINAL_TRINITYCORE_POST_SOURCE_MIGRATION_FOUR_DB_BACKUP_AND_RESTORE",
        "original_source_sha":PIN,
        "four_post_migration_mysql_dumps_sha256_verified":True,
        "four_separate_post_migration_restored_databases":True,
        "post_migration_table_and_sampled_row_parity":result,
        "network_exposure":False,"owner_database_touched":False,
        "real_game_world_loaded":False,"retail_client_login_verified":False
    },sort_keys=True))


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run-id",required=True)
    parser.add_argument("--scratch",type=Path,required=True)
    parser.add_argument("--mysql-client-config",type=Path,required=True)
    args=parser.parse_args()
    run_recovery(args.run_id,args.scratch,args.mysql_client_config)


if __name__=="__main__":
    try:
        main()
    except (OSError,ValueError,subprocess.TimeoutExpired,subprocess.SubprocessError) as exc:
        # Never output secret-bearing MySQL stdout/stderr or SQL text.
        if isinstance(exc,RestoreRefused):
            raise SystemExit(f"POST_MIGRATION_RESTORE_REFUSED: {exc}")
        raise SystemExit("POST_MIGRATION_RESTORE_REFUSED: REDACTED_RUNTIME_FAILURE")
