#!/bin/bash

if pgrep -x steam >/dev/null; then
    echo "Steam needs to be shutdown in order for Modlunky2SteamDeck to run. Shutting down Steam now.."
    steam -shutdown &

    # Initialize a counter for the timeout
    counter=0
    max_iterations=20

    while pgrep -x steam >/dev/null; do
        if [ "$counter" -ge "$max_iterations" ]; then
            echo "Timed out waiting for Steam to shut down."
            exit 1
        fi

        echo "Steam is being shut down, please wait.."
        sleep 3
        ((counter++))
    done

    echo "Steam has been shut down, continuing install of Modlunky2SteamDeck"
fi


# Fetch the latest Modlunky2SteamDeck release
api_url="https://api.github.com/repos/JulianDeclercq/Modlunky2SteamDeck/releases/latest"
echo "Fetching latest release data from $api_url"

# Pick the asset by name, because the order of a release's assets is not stable
download_url=$(curl -fsSL "$api_url" | jq -r '.assets[] | select(.name == "Modlunky2SteamDeck") | .browser_download_url')

if [ -z "$download_url" ]; then
    echo "Download URL could not be found."
    exit 1
fi

# Download the release
installer_dir=$(mktemp -d)
trap 'rm -rf "$installer_dir"' EXIT
echo "Downloading latest release from $download_url"
curl -fL -o "$installer_dir/Modlunky2SteamDeck" "$download_url" || exit 1

echo "Download of Modlunky2SteamDeck completed, running now."

# Execute the release
chmod +x "$installer_dir/Modlunky2SteamDeck"
"$installer_dir/Modlunky2SteamDeck"
