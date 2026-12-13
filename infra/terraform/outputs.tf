output "vpc_network_name" {
  description = "Назва створеної приватної мережі"
  value       = docker_network.fridgechef_vpc.name
}

output "server_private_ip" {
  description = "Внутрішня IP-адреса сервера в приватній мережі"
  value       = var.server_private_ip
}

output "server_public_ip" {
  description = "Зовнішня IP-адреса інтерфейсу доступу до сервера"
  value       = var.admin_cidr
}

output "ssh_port" {
  description = "Зовнішній порт для SSH-підключення"
  value       = var.ssh_host_port
}

output "ssh_command" {
  description = "Готова команда для підключення до сервера по SSH"
  value       = "ssh -i ~/.ssh/fridgechef_ed25519 -p ${var.ssh_host_port} ubuntu@${var.admin_cidr}"
}
