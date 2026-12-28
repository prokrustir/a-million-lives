# box

Run [Claude Code](https://code.claude.com/docs) for this project in a plain Docker container, isolated from the credentials and files on your host machine.

The container sees only this repository and its own home volume. Your host home directory, SSH keys, cloud credentials and environment variables are not passed in.

## Requirements

- Docker, installed and running
- Bash

## Layout

```
<project>/        repository, mounted at /workspace
├── box/          these scripts, read-only inside the container
└── ...           project files, read-write
```

`box/` is read-only in the container because its scripts run on the host. Code running in the container cannot change them.

## Getting started

From the repository root on the host:

```bash
./box/start.sh
```

This builds the image if needed, starts the container, checks the isolation and opens a shell. On first use, sign in inside the container:

```bash
gh auth login
git config --global user.name "Your Name"
git config --global user.email "you@example.com"
claude
```

For GitHub, choose HTTPS and paste a [fine-grained personal access token](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/managing-your-personal-access-tokens) limited to the repositories you need.

## Commands

| Command | What it does |
| --- | --- |
| `./box/start.sh` | Start the container, or open another shell in it |
| `./box/start.sh --rebuild` | Rebuild the image with the latest Claude Code |
| `./box/check.sh` | Check mounts, environment variables and SSH agent access |
| `./box/stop.sh` | Stop the container; sign-ins and files are kept |
| `./box/stop.sh --purge` | Also delete the container's sign-ins and history |

## Configuration

- **Ports:** set `PORTS` in `config.sh`, for example `PORTS="3000 5173"`, then stop and start the container. Ports are published on the host's `localhost` only. Servers in the container must listen on `0.0.0.0`.
- **Packages:** add them to the `Dockerfile` and run `./box/start.sh --rebuild`. The container has no `sudo`.

## Security notes

- Run Git and project code inside the container. On the host, they use your host credentials, and Git hooks run outside the isolation.
- Review changes to `box/` before running its scripts on the host.
- Everything in the repository directory is visible in the container, including untracked files such as `.env`.
- Network access is not restricted. The container can reach the internet and possibly services on the host, local network or VPN.
- Containers share a kernel with the system that runs Docker. For stronger isolation, use a dedicated virtual machine.
