#!/usr/bin/env python3
"""
Script de migration automatique vers l'architecture en couches
Déplace les fichiers et met à jour les namespaces automatiquement
"""

import os
import shutil
from pathlib import Path
import re

# Chemins
SOLUTION_ROOT = Path("D:/Dot net/print_attestation")
API_PROJECT = SOLUTION_ROOT
CORE_PROJECT = SOLUTION_ROOT / "print_attestation.Core"
INFRA_PROJECT = SOLUTION_ROOT / "print_attestation.Infrastructure"
WORKER_PROJECT = SOLUTION_ROOT / "print_attestation.Worker"

# Création des répertoires
def ensure_dirs():
	"""Crée les répertoires nécessaires s'ils n'existent pas"""
	dirs = [
		CORE_PROJECT / "Dtos",
		CORE_PROJECT / "Enum",
		CORE_PROJECT / "Interface",
		CORE_PROJECT / "Security",
		CORE_PROJECT / "Tools",
		INFRA_PROJECT / "Model",
		INFRA_PROJECT / "Implementation",
		INFRA_PROJECT / "Data",
		INFRA_PROJECT / "Services",
		WORKER_PROJECT / "Services",
	]
	for d in dirs:
		d.mkdir(parents=True, exist_ok=True)
		print(f"✓ Répertoire vérifié/créé: {d.relative_to(SOLUTION_ROOT)}")

def copy_and_update_namespace(src, dst, old_ns, new_ns):
	"""Copie un fichier et met à jour son namespace"""
	if not src.exists():
		print(f"⚠ Fichier non trouvé: {src}")
		return False

	# Lire le fichier
	with open(src, 'r', encoding='utf-8') as f:
		content = f.read()

	# Remplacer les namespaces
	updated_content = re.sub(
		rf'\bnamespace\s+{re.escape(old_ns)}\b',
		f'namespace {new_ns}',
		content
	)

	# Remplacer les using
	updated_content = re.sub(
		rf'\busing\s+{re.escape(old_ns)}',
		f'using {new_ns}',
		updated_content
	)

	# Créer le répertoire destinataire si nécessaire
	dst.parent.mkdir(parents=True, exist_ok=True)

	# Écrire le fichier
	with open(dst, 'w', encoding='utf-8') as f:
		f.write(updated_content)

	print(f"✓ Copié et mis à jour: {dst.relative_to(SOLUTION_ROOT)}")
	return True

def migrate_directory(src_dir, dst_dir, namespace_mapping):
	"""Copie et met à jour un répertoire entier"""
	src = API_PROJECT / src_dir
	if not src.exists():
		print(f"⚠ Répertoire source non trouvé: {src_dir}")
		return

	for src_file in src.rglob("*.cs"):
		# Calculer le chemin de destination
		rel_path = src_file.relative_to(src)
		dst_file = dst_dir / rel_path

		# Remplacer les namespaces
		updated_content = None
		with open(src_file, 'r', encoding='utf-8') as f:
			content = f.read()
			updated_content = content

		for old_ns, new_ns in namespace_mapping.items():
			updated_content = re.sub(
				rf'\b{re.escape(old_ns)}\.?(?=[A-Z]|\s|;|\()',
				new_ns,
				updated_content
			)

		# Créer le répertoire de destination
		dst_file.parent.mkdir(parents=True, exist_ok=True)

		# Écrire le fichier
		with open(dst_file, 'w', encoding='utf-8') as f:
			f.write(updated_content)

		print(f"✓ Copié: {dst_file.relative_to(SOLUTION_ROOT)}")

# Exécution
if __name__ == "__main__":
	print("=" * 60)
	print("Migration Architecture en Couches")
	print("=" * 60)

	# Créer les répertoires
	print("\n[1/4] Création des répertoires...")
	ensure_dirs()

	# Migration Core
	print("\n[2/4] Migration version Core (DTOs, Interfaces, Enums, Security)...")
	core_namespaces = {
		"print_attestation.Dtos": "print_attestation.Core.Dtos",
		"print_attestation.Enum": "print_attestation.Core.Enum",
		"print_attestation.Interface": "print_attestation.Core.Interface",
		"print_attestation.Security": "print_attestation.Core.Security",
		"print_attestation.Tools": "print_attestation.Core.Tools",
	}

	for src_dir in ["Dtos", "Enum", "Interface", "Security", "Tools"]:
		migrate_directory(src_dir, getattr(CORE_PROJECT, src_dir, None) or CORE_PROJECT / src_dir, core_namespaces)

	# Migration Infrastructure
	print("\n[3/4] Migration Infrastructure (Models, Repositories, Services)...")
	infra_namespaces = {
		"print_attestation.Model": "print_attestation.Infrastructure.Model",
		"print_attestation.Implementation": "print_attestation.Infrastructure.Implementation",
		"print_attestation.Interface.ContextDb": "print_attestation.Infrastructure.Data",
	}

	for src_dir in ["Model", "Implementation"]:
		migrate_directory(src_dir, INFRA_PROJECT / src_dir, infra_namespaces)

	# Migration du ContextDb
	ctx_src = API_PROJECT / "Interface" / "ContextDb" / "askContext.cs"
	if ctx_src.exists():
		copy_and_update_namespace(
			ctx_src,
			INFRA_PROJECT / "Data" / "askContext.cs",
			"print_attestation.Interface.ContextDb",
			"print_attestation.Infrastructure.Data"
		)

	# Services externes vers Infrastructure
	print("\n[4/4] Migration Services externes vers Infrastructure...")
	services = ["ServiceAsaci", "ServiceMessagerie", "TraceService", "OracleService"]
	for svc in services:
		src = API_PROJECT / "Services" / f"{svc}.cs"
		if src.exists():
			copy_and_update_namespace(
				src,
				INFRA_PROJECT / "Services" / f"{svc}.cs",
				"print_attestation.Services",
				"print_attestation.Infrastructure.Services"
			)

	print("\n" + "=" * 60)
	print("✓ Migration terminée!")
	print("=" * 60)
	print("\nProchaines étapes:")
	print("1. Vérifier la compilation: dotnet build")
	print("2. Supprimer les fichiers sources de l'API après vérification")
	print("3. Mettre à jour Program.cs dans chaque projet")
	print("4. Tester l'application complète")
