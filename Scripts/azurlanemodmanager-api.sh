#!/bin/sh
# Starts the AzurLaneModManager mod server, and swaps in an update when an app asked for one.
# Start this script instead of the mod server itself; a mod server started directly hands over to this script.
#
#   ./azurlanemodmanager-api.sh [--key=value ...]
#
# The settings are in Api/appsettings.json. Every argument goes to the mod server.
# It stops with Ctrl+C, kill, or systemctl stop when a systemd service runs it.
#
# How an update goes (the names are those of ReleaseLayout and StartScript in the source code):
#   1. The mod server unpacks the new version into Update/Api/ and ends with exit code 75.
#   2. This script replaces itself with the new version's, writes the journal, and starts over as the new script.
#   3. At its start, a script that finds a journal swaps the directories and deletes the old version.
# The journal stays until the swap is finished or undone, so one that a power cut interrupted goes on at the next start.

directory=$(dirname -- "$(readlink -f -- "$0")")
script="$directory/azurlanemodmanager-api.sh"
program_directory="$directory/Api"
update_directory="$directory/Update/Api"
new_program_directory="$update_directory/Api"
new_script="$update_directory/azurlanemodmanager-api.sh"
previous_directory="$update_directory/Previous"
previous_program_directory="$previous_directory/Api"
journal="$update_directory/swap-journal.txt"

update_requested=75
server=
stopping=

say() {
    echo "azurlanemodmanager-api: $*" >&2
}

# Waits until everything written so far is on the disk, so a power cut cannot lose it after a later step.
# It never counts as a failed step: systemctl stop also ends the commands this script runs, and everything is written by then.
flush() {
    sync || true
}

# The journal is replaced in one step, so it never holds half a word.
write_journal() {
    flush
    echo "$1" > "$journal.new" && mv -f "$journal.new" "$journal" || return 1
    flush
}

# Read by the shell itself, so nothing else can fail here.
swap_is_done() {
    state=
    read -r state < "$journal"
    [ "$state" = "done" ]
}

# Replaces this script with the new version's and starts that one, which does the swap.
# Returns only when there is no update, or it could not be started.
start_update() {
    if [ ! -d "$new_program_directory" ] || [ ! -f "$new_script" ]; then
        say "No update is unpacked; starting the mod server as it was."
        return
    fi

    # Moved over the old script in one step: a shell reads its script as it goes, and keeps reading the file it opened.
    if rm -rf "$previous_directory" && cp "$new_script" "$script.new" && chmod 755 "$script.new" && flush && mv -f "$script.new" "$script" && write_journal swapping; then
        # The new script would not know of a stop asked for in the meantime; the next start does the swap.
        if [ -n "$stopping" ]; then
            exit 0
        fi

        exec /bin/sh "$script" "$@"
    fi

    say "The update could not be started; starting the mod server as it was."
}

# Each step looks at what is already done, so a swap that was cut off goes on where it was.
swap_in() {
    if [ -d "$new_program_directory" ]; then
        mkdir -p "$previous_directory" || return 1
        if [ -d "$program_directory" ]; then
            mv "$program_directory" "$previous_program_directory" || return 1
        fi
        mv "$new_program_directory" "$program_directory" || return 1
    fi

    # The user's settings; the mod server has a default for every setting the old files do not have.
    for settings in appsettings.json appsettings.Local.json; do
        if [ -f "$previous_program_directory/$settings" ]; then
            cp -p "$previous_program_directory/$settings" "$program_directory/$settings" || return 1
        fi
    done
}

undo_swap() {
    if [ -d "$previous_program_directory" ]; then
        if [ -d "$program_directory" ]; then
            mv "$program_directory" "$new_program_directory" || return 1
        fi
        mv "$previous_program_directory" "$program_directory" || return 1
    fi

    rm -f "$journal"
}

# Finishes the swap the journal says was started; the journal goes last, so what could not be deleted is tried again at the next start.
finish_swap() {
    [ -f "$journal" ] || return 0

    if ! swap_is_done; then
        swap_in && write_journal "done"
        # Asks the journal itself: once it says done, an undo that is cut off would lose the old version and its settings.
        if swap_is_done; then
            say "The mod server is updated."
        elif undo_swap; then
            say "The update failed; starting the mod server as it was."
            return 0
        else
            say "The update failed and could not be undone. Check that this user can write to $directory, then start this script again."
            return 1
        fi
    fi

    rm -rf "$previous_directory" "$new_script" && rm -f "$journal" && rmdir "$update_directory" "$directory/Update" 2>/dev/null
    return 0
}

# The mod server runs in the background, because a shell only handles a signal once a program in the foreground has ended.
stop_server() {
    stopping=1
    if [ -n "$server" ]; then
        kill -TERM "$server" 2>/dev/null
    fi
}

run_server() {
    AZURLANEMODMANAGER_STARTED_BY_SCRIPT=1 "$program_directory/AzurLaneModManager.Api" "$@" &
    server=$!

    # A signal that came just before the mod server was started.
    if [ -n "$stopping" ]; then
        kill -TERM "$server" 2>/dev/null
    fi

    # A signal ends the wait early, while the mod server still finishes its requests.
    wait "$server"
    exit_code=$?
    while kill -0 "$server" 2>/dev/null; do
        wait "$server"
        exit_code=$?
    done
    server=
}

trap stop_server TERM INT HUP

finish_swap || exit 1
while [ -z "$stopping" ]; do
    run_server "$@"
    if [ "$exit_code" -ne "$update_requested" ]; then
        exit "$exit_code"
    fi

    if [ -z "$stopping" ]; then
        start_update "$@"
    fi
done

exit 0
