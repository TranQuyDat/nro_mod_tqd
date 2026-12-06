#!/usr/bin/env python3
import argparse
import base64
import binascii
import hmac
import json
import os
from pathlib import Path
import re
import secrets
import socketserver
import subprocess
import tempfile


APPLICATION = "dragonboy250-clean-mod"
MAX_REQUEST_SIZE = 65536
MAX_PASSWORD_BYTES = 2560
ID_PATTERN = re.compile(r"^[0-9a-f]{32}$")
ERROR_KEYRING = "Linux Secret Service failed. Check that the keyring is available and unlocked."


class RequestError(Exception):
    pass


def encode_field(value):
    return base64.b64encode(value.encode("utf-8")).decode("ascii")


def decode_field(value):
    try:
        return base64.b64decode(value, validate=True).decode("utf-8")
    except (binascii.Error, UnicodeDecodeError) as error:
        raise RequestError("The keyring helper received invalid data.") from error


def validate_id(account_id):
    if not ID_PATTERN.fullmatch(account_id):
        raise RequestError("Invalid account identifier.")


def state_directory():
    config_root = Path(os.environ.get("XDG_CONFIG_HOME", Path.home() / ".config"))
    directory = config_root / "DragonBoyMod"
    directory.mkdir(mode=0o700, parents=True, exist_ok=True)
    os.chmod(directory, 0o700)
    return directory


def index_path():
    return state_directory() / "account-ids.json"


def read_ids():
    path = index_path()
    try:
        with path.open("r", encoding="utf-8") as file:
            ids = json.load(file)
    except FileNotFoundError:
        return []
    except (OSError, json.JSONDecodeError) as error:
        raise RequestError("The local account index could not be read.") from error
    if not isinstance(ids, list) or any(not isinstance(item, str) for item in ids):
        raise RequestError("The local account index is invalid.")
    for account_id in ids:
        validate_id(account_id)
    return ids


def write_ids(ids):
    path = index_path()
    file_descriptor, temporary_path = tempfile.mkstemp(prefix=".account-ids-", dir=path.parent)
    try:
        os.fchmod(file_descriptor, 0o600)
        with os.fdopen(file_descriptor, "w", encoding="utf-8") as file:
            json.dump(ids, file, separators=(",", ":"))
            file.flush()
            os.fsync(file.fileno())
        os.replace(temporary_path, path)
    except OSError as error:
        try:
            os.unlink(temporary_path)
        except FileNotFoundError:
            pass
        raise RequestError("The local account index could not be updated.") from error


def secret_tool(arguments, secret_input=None):
    try:
        result = subprocess.run(
            ["secret-tool", *arguments],
            input=secret_input,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            timeout=120,
            check=False,
        )
    except (OSError, subprocess.TimeoutExpired) as error:
        raise RequestError(ERROR_KEYRING) from error
    if result.returncode != 0:
        raise RequestError(ERROR_KEYRING)
    return result.stdout


def secret_arguments(operation, account_id):
    return [operation, "application", APPLICATION, "id", account_id]


def encode_secret(label, username, password):
    return "\t".join(encode_field(value) for value in (label, username, password)).encode("ascii") + b"\n"


def read_secret(account_id):
    output = secret_tool(secret_arguments("lookup", account_id))
    try:
        fields = output.rstrip(b"\r\n").decode("ascii").split("\t")
        if len(fields) != 3:
            raise ValueError("invalid secret")
        return tuple(decode_field(field) for field in fields)
    except (UnicodeDecodeError, ValueError, RequestError) as error:
        raise RequestError("The saved keyring entry is invalid.") from error


def store_secret(account_id, label, username, password):
    secret_tool(
        ["store", "--label=DragonBoy250 account", "application", APPLICATION, "id", account_id],
        encode_secret(label, username, password),
    )


def clear_secret(account_id):
    secret_tool(secret_arguments("clear", account_id))


def save_account(account_id, label, username, password):
    validate_id(account_id)
    if not label.strip() or len(label) > 128:
        raise RequestError("Account labels must contain between 1 and 128 characters.")
    if not username.strip() or len(username) > 256:
        raise RequestError("Account usernames must contain between 1 and 256 characters.")
    if not password or len(password.encode("utf-8")) > MAX_PASSWORD_BYTES:
        raise RequestError("The account password is empty or exceeds the supported size.")

    ids = read_ids()
    if account_id in ids:
        raise RequestError("That account already exists.")

    store_secret(account_id, label, username, password)
    try:
        write_ids(ids + [account_id])
    except RequestError as error:
        try:
            clear_secret(account_id)
        except RequestError as cleanup_error:
            raise RequestError("The account index could not be updated; the new keyring entry may need manual removal.") from cleanup_error
        raise error


def list_accounts():
    accounts = []
    for account_id in read_ids():
        label, username, _ = read_secret(account_id)
        accounts.append((account_id, label, username))
    return accounts


def load_account(account_id):
    validate_id(account_id)
    if account_id not in read_ids():
        raise RequestError("The selected account was not found.")
    label, username, password = read_secret(account_id)
    return account_id, label, username, password


def delete_account(account_id):
    validate_id(account_id)
    ids = read_ids()
    if account_id not in ids:
        raise RequestError("The selected account was not found.")

    label, username, password = read_secret(account_id)
    clear_secret(account_id)
    try:
        write_ids([item for item in ids if item != account_id])
    except RequestError as error:
        try:
            store_secret(account_id, label, username, password)
        except RequestError as cleanup_error:
            raise RequestError("The account index could not be updated; the deleted keyring entry could not be restored.") from cleanup_error
        raise error


def dispatch(fields):
    if len(fields) < 2:
        raise RequestError("Invalid request.")

    operation = fields[1]
    values = fields[2:]
    if operation == "list" and not values:
        response = ["OK"]
        for account_id, label, username in list_accounts():
            response.extend((account_id, label, username))
        return response
    if operation == "save" and len(values) == 4:
        save_account(*values)
        return ["OK"]
    if operation == "load" and len(values) == 1:
        return ["OK", *load_account(values[0])]
    if operation == "delete" and len(values) == 1:
        delete_account(values[0])
        return ["OK"]
    raise RequestError("Invalid request.")


class Handler(socketserver.StreamRequestHandler):
    def handle(self):
        self.request.settimeout(130)
        line = self.rfile.readline(MAX_REQUEST_SIZE + 1)
        if len(line) > MAX_REQUEST_SIZE or not line.endswith(b"\n"):
            self.write_response(["ERR", "The request is too large or incomplete."])
            return
        try:
            encoded_fields = line.rstrip(b"\r\n").decode("ascii").split("\t")
            fields = [decode_field(field) for field in encoded_fields]
            if not fields or not hmac.compare_digest(fields[0], self.server.token):
                raise RequestError("The keyring helper rejected the request.")
            response = dispatch(fields)
        except (UnicodeDecodeError, RequestError) as error:
            response = ["ERR", str(error)]
        except (OSError, ValueError, subprocess.SubprocessError) as error:
            response = ["ERR", ERROR_KEYRING]
        self.write_response(response)

    def write_response(self, fields):
        line = "\t".join(encode_field(field) for field in fields) + "\n"
        self.wfile.write(line.encode("ascii"))


class Server(socketserver.ThreadingMixIn, socketserver.TCPServer):
    allow_reuse_address = True
    daemon_threads = True


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--endpoint-file", required=True)
    arguments = parser.parse_args()

    with Server(("127.0.0.1", 0), Handler) as server:
        server.token = secrets.token_urlsafe(32)
        endpoint = Path(arguments.endpoint_file)
        descriptor = os.open(endpoint, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
        with os.fdopen(descriptor, "w", encoding="ascii") as file:
            file.write(f"{server.server_address[1]}\n{server.token}\n")
            file.flush()
            os.fsync(file.fileno())
        server.serve_forever()


if __name__ == "__main__":
    main()
