---
title: Docker Compose
description: Setting up QSM.Web inside a container with Docker
---

This guide will help you set up QSM.Web within Docker. Please note
that all servers will run inside the container, so this method does not solve
the lack of separation of concerns issue.

## Prerequisites

1. Docker
2. Docker Compose
3. Git

## Steps

First, Clone the Git repository, go into the directory, and copy the starter config over by running:

```bash
git clone https://github.com/lines-of-codes/QSMSharp.git
cd QSMSharp/QSM.Web
cp appsettings.Example.jsonc appsettings.jsonc
cd ..
```

Now, Simply run the following to build and run QSM.Web:

```bash
docker compose up --build -d
```

The server will be started on http://localhost:8080 (and binds to all interfaces), feel
free to [adjust the port mapping](https://docs.docker.com/reference/compose-file/services/#ports)
within the `compose.yaml` file.

## Maintenance Guide

To update, Run `git pull` and the Docker Compose up command above again.

At times you may want to jump to a specific commit, Run `git checkout <commit>` (For example, `git checkout 4eeca32`) then run the Docker Compose up command.
