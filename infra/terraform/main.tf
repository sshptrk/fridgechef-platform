locals {
  ssh_public_key = trimspace(file(pathexpand(var.ssh_public_key_path)))
}

# 1. Ізольована віртуальна мережа (аналог VPC)
resource "docker_network" "fridgechef_vpc" {
  name   = "${var.project_name}_vpc_net"
  driver = "bridge"

  ipam_config {
    subnet  = var.vpc_subnet_cidr
    gateway = "10.20.0.1"
  }

  labels {
    label = "project"
    value = var.project_name
  }
  labels {
    label = "managed_by"
    value = "terraform"
  }
}

# 2. Базовий образ сервера Ubuntu 24.04 LTS із SSH
resource "docker_image" "ubuntu_vm" {
  name = "${var.project_name}-ubuntu-vm:24.04"

  build {
    context    = path.module
    dockerfile = "Dockerfile.vm"
  }

  triggers = {
    dockerfile_sha = filesha256("${path.module}/Dockerfile.vm")
  }
}

# 3. Віртуальний сервер застосунку (Security rules: відкрито лише 22 та 80 на admin_cidr)
resource "docker_container" "app_server" {
  name       = "${var.project_name}-app-server"
  hostname   = "${var.project_name}-vm"
  image      = docker_image.ubuntu_vm.image_id
  privileged = true
  restart    = "unless-stopped"

  # Автоматичне встановлення SSH-ключа адміністратора при створенні вузла
  provisioner "local-exec" {
    command = <<-EOT
      docker exec ${self.name} bash -c "mkdir -p /home/ubuntu/.ssh && echo '${local.ssh_public_key}' > /home/ubuntu/.ssh/authorized_keys && chown -R ubuntu:ubuntu /home/ubuntu/.ssh && chmod 700 /home/ubuntu/.ssh && chmod 600 /home/ubuntu/.ssh/authorized_keys"
    EOT
  }

  networks_advanced {
    name         = docker_network.fridgechef_vpc.name
    ipv4_address = var.server_private_ip
  }

  # Принцип найменших привілеїв: відкрито лише SSH (22) та HTTP (80)
  ports {
    internal = 22
    external = var.ssh_host_port
    ip       = var.admin_cidr
    protocol = "tcp"
  }

  ports {
    internal = 80
    external = var.http_host_port
    ip       = "0.0.0.0"
    protocol = "tcp"
  }

  labels {
    label = "project"
    value = var.project_name
  }
  labels {
    label = "managed_by"
    value = "terraform"
  }
}
